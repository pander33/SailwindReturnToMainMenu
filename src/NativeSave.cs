using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Serialization.Formatters.Binary;
using HarmonyLib;

namespace Sailwind.ReturnToMenu
{
    internal sealed class SaveTicket
    {
        internal readonly SaveLoadManager Manager;
        internal readonly int Slot;
        internal readonly SlotWrite Write;
        internal bool Claimed, Stepped, Done, Cancelled;
        internal string Failure;
        internal IEnumerator Iterator;
        internal SaveTicket(SaveLoadManager manager)
        {
            Manager=manager; Slot=SaveSlots.currentSlot;
            if (SaveSlots.slotsActive == null || Slot < 0 || Slot >= SaveSlots.slotsActive.Length ||
                !SlotWrite.SamePath(SaveSlots.GetCurrentSavePath(),SaveSlots.GetSlotSavePath(Slot)))
                throw new InvalidOperationException("No valid local save slot is selected.");
            Write=new SlotWrite(SaveSlots.GetSlotSavePath(Slot), i=>SaveSlots.GetBackupPath(Slot,i));
        }
        internal void Validate()
        {
            if (Cancelled || !Manager || Manager != SaveLoadManager.instance || Slot != SaveSlots.currentSlot ||
                !GameState.playing || GameState.currentlyLoading || GameState.recovering || !SaveLoadManager.readyToSave ||
                Plugin.CoopPresent())
                throw new InvalidOperationException("The active world, session or save slot changed.");
        }
        internal void Abort(string reason)
        {
            if (Done) return;
            Failure=reason; Cancelled=Done=true;
            // DoSaveGame does not clear busy on exceptions. We checked it was clear just before
            // this exact iterator started; another writer cannot have acquired it in the meantime.
            if (Stepped && Manager && Manager == SaveLoadManager.instance && NativeSave.IsBusy(Manager))
                NativeSave.Busy.SetValue(Manager,false);
            Write.Dispose();
        }
    }

    internal static class NativeSave
    {
        internal static readonly FieldInfo Busy=AccessTools.Field(typeof(SaveLoadManager),"busy");
        [ThreadStatic] private static SaveTicket requesting, inside;
        private static Type nativeIterator;
        internal static bool IsBusy(SaveLoadManager manager) => (bool)Busy.GetValue(manager);
        internal static void Install(Harmony h)
        {
            Type t=typeof(SaveLoadManager);
            var factory=AccessTools.DeclaredMethod(t,"DoSaveGame",new[]{typeof(bool)});
            var iterator=t.GetNestedTypes(BindingFlags.NonPublic).Single(n=>
                n.Name.StartsWith("<DoSaveGame>",StringComparison.Ordinal) && typeof(IEnumerator).IsAssignableFrom(n));
            nativeIterator=iterator;
            var step=AccessTools.DeclaredMethod(iterator,"MoveNext");
            if (Busy == null || Busy.FieldType != typeof(bool) || factory?.ReturnType != typeof(IEnumerator) ||
                step?.ReturnType != typeof(bool)) throw new NotSupportedException("Unknown native save routine.");
            h.Patch(step,transpiler:new HarmonyMethod(typeof(NativeSave),nameof(Instrument)) { priority=Priority.Last });
            h.Patch(factory,postfix:new HarmonyMethod(typeof(NativeSave),nameof(ObserveFactory)) { priority=Priority.Last });
        }
        internal static void Begin(SaveTicket t)
        {
            t.Validate();
            if (!CanStart(t.Manager))
                throw new InvalidOperationException("Wait until the game can save.");
            requesting=t;
            try { t.Manager.SaveGame(true); }
            finally { requesting=null; }
            if (!t.Claimed) throw new InvalidOperationException("The game did not start the requested save.");
        }
        internal static bool CanStart(SaveLoadManager manager) =>
            SaveLoadManager.readyToSave && !GameState.currentlyLoading && !GameState.recovering &&
            !IsBusy(manager) && !GameState.inBed && !GameState.currentShipyard && !GameState.sleeping &&
            GameState.loadingScenes == 0 && !GameState.loadingBoatLocalItems;
        private static void ObserveFactory(SaveLoadManager __instance,ref IEnumerator __result)
        {
            var t=requesting;
            if (t==null || t.Claimed || t.Manager != __instance || __result == null || __result.GetType() != nativeIterator) return;
            t.Claimed=true; t.Iterator=__result; __result=Track(t,__result);
        }
        private static IEnumerator Track(SaveTicket t,IEnumerator original)
        {
            try
            {
                while (!t.Done)
                {
                    bool more=false; object value=null;
                    try
                    {
                        t.Validate();
                        SaveTicket prev=inside; inside=t;
                        try { t.Stepped=true; more=original.MoveNext(); if (more) value=original.Current; }
                        finally { inside=prev; }
                        if (!more)
                        {
                            t.Validate();
                            if (IsBusy(t.Manager)) throw new IOException("The native save did not finish.");
                            t.Write.Publish(SaveSlots.GetCurrentSavePath());
                            t.Done=true;
                        }
                    }
                    catch (Exception e) { t.Abort(e.Message); }
                    if (!more || t.Done) yield break;
                    yield return value;
                }
            }
            finally
            {
                try { (original as IDisposable)?.Dispose(); }
                finally
                {
                    if (!t.Done) t.Abort("The native save was interrupted.");
                    else t.Write.Dispose();
                }
            }
        }
        // Only a native serializer running inside our specific, clicked return's iterator gets a
        // staging file. Every ordinary autosave, quit, or other mod's save uses its original calls.
        private static IEnumerable<CodeInstruction> Instrument(IEnumerable<CodeInstruction> instructions)
        {
            var code=instructions.ToList();
            int rotate=Exact(code,AccessTools.Method(typeof(SaveSlots),nameof(SaveSlots.PushBackups)));
            int create=Exact(code,AccessTools.Method(typeof(File),nameof(File.Create),new[]{typeof(string)}));
            int serialize=Exact(code,AccessTools.Method(typeof(BinaryFormatter),nameof(BinaryFormatter.Serialize),new[]{typeof(Stream),typeof(object)}));
            int close=Exact(code,AccessTools.Method(typeof(Stream),nameof(Stream.Close),Type.EmptyTypes));
            if (!(rotate<create && create<serialize && serialize<close))
                throw new NotSupportedException("Unknown ordering of native save operations.");
            for (int i=0;i<code.Count;i++)
            {
                string name=i==rotate?nameof(Backups):i==create?nameof(Open):i==close?nameof(Close):null;
                if(name==null) { yield return code[i]; continue; }
                // Preserve branch targets on the added iterator argument, not on the call past it.
                var load=code[i]; load.opcode=OpCodes.Ldarg_0; load.operand=null;
                yield return load;
                yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(NativeSave),name));
            }
        }
        private static int Exact(List<CodeInstruction> code,MethodInfo target)
        {
            var hits=code.Select((x,i)=>new {x,i}).Where(z=>
                (z.x.opcode==OpCodes.Call || z.x.opcode==OpCodes.Callvirt) && Equals(z.x.operand,target)).ToArray();
            if (target==null || hits.Length!=1) throw new NotSupportedException("Native save pattern is unavailable.");
            return hits[0].i;
        }
        // Nested saves, other managers, and unrelated iterators on the same thread remain native.
        private static bool Ours(object machine) => inside!=null && ReferenceEquals(inside.Iterator,machine);
        private static void Backups(object machine)
        { if (!Ours(machine)) SaveSlots.PushBackups(); else inside.Write.ScheduleBackups(); }
        private static FileStream Open(string path,object machine) => !Ours(machine) ? File.Create(path) : inside.Write.Open(path);
        private static void Close(Stream stream,object machine)
        { if (!Ours(machine)) stream.Close(); else inside.Write.Seal(stream); }
    }
}

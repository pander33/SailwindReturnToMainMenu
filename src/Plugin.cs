using System;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Sailwind.ReturnToMenu
{
    [BepInPlugin(Id,"Sailwind Return to Main Menu","0.1.0")]
    [BepInDependency(CoopBridge.Guid,BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal const string Id="com.pander33.sailwind.returntomainmenu";
        private Harmony harmony;
        private StartMenu menu; private MenuRow row; private SaveTicket ticket;
        private bool solo, reloading, sawBoot, timeoutReported;
        private StartMenu departed; private float confirmUntil, messageUntil, deadline, nextBind;
        internal static bool CoopPresent() => Chainloader.PluginInfos.ContainsKey(CoopBridge.Guid);
        private void Start()
        {
            try
            {
                bool present=Chainloader.PluginInfos.TryGetValue(CoopBridge.Guid,out var info);
                var assembly=(present && info.Instance)?info.Instance.GetType().Assembly:null;
                // An assembly present but not registered (failed/late load) must never be treated
                // as guaranteed vanilla. Never load a third-party assembly merely to probe it.
                var loaded=assembly??AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a=>a.GetName().Name=="SailwindCoop");
                var route=CoopBridge.Select(present||loaded!=null,assembly?.GetType(CoopBridge.Type,false));
                if (route!=Route.Solo)
                {
                    if(route==Route.Cooperative) Logger.LogInfo("SailwindCoop owns return to title. No solo hooks installed.");
                    else Logger.LogWarning("This SailwindCoop build lacks the return-to-title bridge. Update Co-op to enable the button. No solo hooks installed.");
                    return;
                }
                if (!WorldReset.HasRequiredFields) throw new NotSupportedException("Incompatible Sailwind menu or world reset fields.");
                harmony=new Harmony(Id); NativeSave.Install(harmony);
                SceneManager.sceneLoaded+=Loaded; solo=true;
            }
            catch(Exception e) { DisableSolo(); Logger.LogError("Return to title disabled: "+e); }
        }
        private void Update()
        {
            if (!solo) return;
            try { Tick(); }
            catch(Exception e) { Logger.LogError(e); if(!reloading) Fail(e.Message, "Exit cancelled"); }
        }
        private void Tick()
        {
            float now=Time.realtimeSinceStartup;
            if (CoopPresent()) { DisableSolo(); Logger.LogWarning("Co-op appeared after startup. Solo exit disabled."); return; }
            if (reloading)
            {
                if(now>=nextBind)
                {
                    nextBind=now+.25f;
                    var fresh=sawBoot?UnityEngine.Object.FindObjectOfType<StartMenu>():null;
                    if (WorldReset.TitleReady(fresh,departed) || WorldReset.AlreadyUsed(fresh,departed))
                    {
                        Logger.LogInfo("Returned to a fresh, interactive title menu.");
                        reloading=false; sawBoot=false; departed=null; menu=null; row=null; return;
                    }
                    if(now>deadline && !timeoutReported)
                    {
                        timeoutReported=true;
                        Logger.LogError("The save is verified, but the new title interface did not become ready in time. No further save or scene load will be attempted.");
                        Notify("Your voyage is saved. If the menu is stuck, restart Sailwind.");
                    }
                }
                return;
            }
            if (ticket!=null)
            {
                if(!ticket.Done && now>=deadline) ticket.Abort("Saving timed out; still in the current world.");
                if(!ticket.Done) return;
                var t=ticket;
                if(t.Failure!=null) { Fail(t.Failure, "Save failed"); return; }
                if(t.Write.BackupWarning!=null && messageUntil==0)
                {
                    Logger.LogWarning(t.Write.BackupWarning);
                    messageUntil=now+4f;
                    row?.SetText("Saved. Backup failed");
                }
                t.Validate();  // Reject intervening changes even after the receipt.
                // Do not yank the player out of gameplay if they cancelled the menu while saving.
                if(row==null || !row.Visible)
                {
                    Fail(t.Write.BackupWarning ?? "Saved. Return cancelled because the pause menu was closed.", "Exit cancelled");
                    return;
                }
                if(t.Write.BackupWarning!=null)
                {
                    if(!NativeSave.CanStart(t.Manager) || Time.timeScale!=0f)
                    {
                        Fail("World resumed or became busy after saving.", "Exit cancelled");
                        return;
                    }
                    if(now<messageUntil) return;
                    // The slot could have been replaced while the warning was visible.
                    t.Write.VerifyPublished();
                }
                ticket=null; messageUntil=0;
                departed=menu; reloading=true; sawBoot=false; timeoutReported=false;
                deadline=now+60f; nextBind=now; row.SetText("Returning...");
                try { WorldReset.Load(); }
                catch { reloading=false; throw; }
                return;
            }
            if (!GameState.playing || GameState.currentlyLoading) { confirmUntil=messageUntil=0; return; }
            if ((row==null || !row.Root) && now>=nextBind)
            {
                nextBind=now+.4f;
                if(!menu) menu=UnityEngine.Object.FindObjectOfType<StartMenu>();
                if (!menu) return;
                var settings=WorldReset.SettingsPage.GetValue(menu) as GameObject;
                if (!settings || !settings.activeInHierarchy) return;
                try { row=MenuRow.Attach(menu,Press); }
                catch (Exception e) { DisableSolo(); Logger.LogError(e); return; }
            }
            if (row!=null && (!row.Visible || (now>=confirmUntil && now>=messageUntil)))
            {
                confirmUntil=messageUntil=0;
                row.SetText("Main Menu");
            }
        }
        private void Press()
        {
            if (!solo || reloading || ticket!=null || row==null || !row.Visible || CoopPresent() ||
                !menu || (int)WorldReset.Animations.GetValue(menu)!=0) return;
            float now=Time.realtimeSinceStartup;
            if (confirmUntil==0 || now>=confirmUntil)
            {
                messageUntil=0; confirmUntil=now+6f;
                row.SetText("Save & return?"); return;
            }
            confirmUntil=0;
            try
            {
                var m=SaveLoadManager.instance;
                if (!m || !GameState.playing || !Application.CanStreamedLevelBeLoaded(0))
                {
                    Fail("The game cannot return to title now.", "Unavailable");
                    return;
                }
                if (!NativeSave.CanStart(m))
                {
                    Fail("Wait until the game can save.", "Busy. Try later");
                    return;
                }
                ticket=new SaveTicket(m); deadline=now+30f; row.SetText("Saving...");
                NativeSave.Begin(ticket);
            }
            catch(Exception e) { Fail(e.Message, "Save failed"); }
        }
        private void Loaded(Scene scene,LoadSceneMode mode)
        {
            if (!reloading || sawBoot || scene.buildIndex!=0 || mode!=LoadSceneMode.Single) return;
            try { WorldReset.EnterBoot(); sawBoot=true; }
            catch(Exception e) { Logger.LogError("The save was verified but resetting the old world failed: "+e); }
        }
        private static void Notify(string msg)
        { try { if(NotificationUi.instance) NotificationUi.instance.ShowNotification(msg); } catch(Exception) {} }
        private void Fail(string reason, string label)
        {
            var t=ticket; ticket=null;
            try { t?.Abort(reason); } catch(Exception e) { Logger.LogError(e); }
            confirmUntil=messageUntil=0;
            Logger.LogWarning("Return cancelled: "+reason);
            // NotificationUi animates with scaled time and cannot open on the pause parchment.
            if (row!=null && row.Visible)
            {
                messageUntil=Time.realtimeSinceStartup+6f;
                row.SetText(label);
            }
            else Notify("Stayed in this world: "+reason);
        }
        private void DisableSolo()
        {
            solo=false; SceneManager.sceneLoaded-=Loaded;
            if(ticket!=null) { ticket.Abort("The mod was disabled."); ticket=null; }
            row?.Unbind(); row=null; menu=null;
            if(harmony!=null) { harmony.UnpatchSelf(); harmony=null; }
        }
        private void OnDestroy() { DisableSolo(); }
    }
}

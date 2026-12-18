using System;
using System.IO;
using System.Linq;
using System.Text;
using Sailwind.ReturnToMenu;

public static class GoodBridge { public static int Calls; public static bool Enable(){Calls++;return true;} }
public static class DecliningBridge { public static bool Enable()=>false; }
public static class ThrowingBridge { public static bool Enable()=>throw new Exception(); }
public static class BadBridge { public static int Enable()=>1; }
internal sealed class BootFlags
{
    public static bool JustGotOutOfBed = true;
    public static readonly bool Frozen = true;
    public static int WrongType = 1;
    public bool Instance = true;
}
internal static class Program
{
    static int ok,failed; static string root;
    static void Check(bool b){if(!b)throw new Exception("assertion failed");}
    static void Case(string n,Action<string> run)
    {
        var path=Path.Combine(root,n,"slot0.save"); Directory.CreateDirectory(Path.GetDirectoryName(path));
        try{run(path);++ok;Console.WriteLine("PASS "+n);}
        catch(Exception e){++failed;Console.WriteLine("FAIL "+n+": "+e);}
    }
    static string Backup(string p,int i)=>p+"_backup"+i;
    static SlotWrite New(string p)=>new SlotWrite(p,i=>Backup(p,i));
    static void Write(SlotWrite t,string p,string payload)
    {
        t.ScheduleBackups(); var s=t.Open(p); var b=Encoding.UTF8.GetBytes(payload);s.Write(b);t.Seal(s);
    }
    static void Reject(Action act)
    {
        try{act();}catch(IOException){return;}
        throw new Exception("Expected rejection.");
    }
    static void Main()
    {
        root=Path.Combine(Path.GetTempPath(),"sailwind-menu-tests-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try {
            var bedExit=typeof(BootFlags).GetField(nameof(BootFlags.JustGotOutOfBed));
            Case("allow_absent_optional_guard",p=>{Check(NativeFields.CompatibleBedExit(null)); NativeFields.ClearBedExit(null);});
            Case("reset_104_disembark_guard_for_next_voyage",p=>{
                Check(NativeFields.CompatibleBedExit(bedExit)); BootFlags.JustGotOutOfBed=true;
                NativeFields.ClearBedExit(bedExit); Check(!BootFlags.JustGotOutOfBed);
            });
            Case("required_field_must_exist",p=>Check(!NativeFields.WritableStatic<bool>(null)));
            Case("reject_incompatible_guard_layout",p=>{
                foreach(var field in new[]{nameof(BootFlags.Frozen),nameof(BootFlags.WrongType),nameof(BootFlags.Instance)})
                    Check(!NativeFields.CompatibleBedExit(typeof(BootFlags).GetField(field)));
            });
            Case("absent",p=>Check(CoopBridge.Select(false,null)==Route.Solo));
            Case("present_no_api",p=>Check(CoopBridge.Select(true,null)==Route.IncompatibleCoop));
            Case("present_good_api",p=>{Check(CoopBridge.Select(true,typeof(GoodBridge))==Route.Cooperative);Check(GoodBridge.Calls==1);});
            Case("declines",p=>Check(CoopBridge.Select(true,typeof(DecliningBridge))==Route.IncompatibleCoop));
            Case("throws",p=>Check(CoopBridge.Select(true,typeof(ThrowingBridge))==Route.IncompatibleCoop));
            Case("wrong_signature",p=>Check(CoopBridge.Select(true,typeof(BadBridge))==Route.IncompatibleCoop));
            Case("first_save",p=>{using var t=New(p);Write(t,p,"new");t.Publish(p);t.VerifyPublished();Check(t.BackupWarning==null&&File.ReadAllText(p)=="new");});
            Case("rotate",p=>{
                File.WriteAllText(p,"old");for(int i=1;i<=5;i++) File.WriteAllText(Backup(p,i),"b"+i);
                using var t=New(p);Write(t,p,"new");Check(File.ReadAllText(p)=="old");t.Publish(p);
                Check(File.ReadAllText(p)=="new"&&File.ReadAllText(Backup(p,1))=="old");
                for(int i=2;i<=5;i++)Check(File.ReadAllText(Backup(p,i))=="b"+(i-1));
            });
            Case("rotate_sparse",p=>{File.WriteAllText(p,"old");File.WriteAllText(Backup(p,2),"b2");File.WriteAllText(Backup(p,5),"b5");
                using var t=New(p);Write(t,p,"new");t.Publish(p);Check(File.ReadAllText(Backup(p,1))=="old"&&!File.Exists(Backup(p,2))&&File.ReadAllText(Backup(p,3))=="b2"&&!File.Exists(Backup(p,5)));});
            Case("first_save_with_old_backups",p=>{File.WriteAllText(Backup(p,1),"b1");using var t=New(p);Write(t,p,"new");t.Publish(p);
                Check(!File.Exists(Backup(p,1))&&File.ReadAllText(Backup(p,2))=="b1");});
            Case("same_content_can_be_new_save",p=>{File.WriteAllText(p,"identical");using var t=New(p);Write(t,p,"identical");t.Publish(p);Check(File.ReadAllText(Backup(p,1))=="identical");});
            Case("existing_file_not_receipt",p=>{File.WriteAllText(p,"old");using var t=New(p);Reject(()=>t.Publish(p));Check(File.ReadAllText(p)=="old");});
            Case("open_wrong_slot",p=>{using var t=New(p);t.ScheduleBackups();Reject(()=>t.Open(p+"x"));Check(!File.Exists(p+"x"));});
            Case("publish_wrong_slot",p=>{File.WriteAllText(p,"old");using var t=New(p);Write(t,p,"new");Reject(()=>t.Publish(p+"x"));Check(File.ReadAllText(p)=="old");});
            Case("incomplete_serializer",p=>{File.WriteAllText(p,"old");using(var t=New(p)){t.ScheduleBackups();t.Open(p).WriteByte(3);}Check(File.ReadAllText(p)=="old"&&Directory.GetFiles(Path.GetDirectoryName(p)).Length==1);});
            Case("different_stream_cannot_ack",p=>{using var t=New(p);t.ScheduleBackups();t.Open(p).WriteByte(3);Reject(()=>t.Seal(new MemoryStream()));});
            Case("empty_save",p=>{using var t=New(p);t.ScheduleBackups();var s=t.Open(p);Reject(()=>t.Seal(s));Check(!File.Exists(p));});
            Case("staged_file_tamper",p=>{File.WriteAllText(p,"old");using var t=New(p);Write(t,p,"new");
                var f=Directory.GetFiles(Path.GetDirectoryName(p),"*.tmp").Single();File.WriteAllText(f,"bad");Reject(()=>t.Publish(p));Check(File.ReadAllText(p)=="old");});
            Case("other_copy_saved_same_timestamp",p=>{File.WriteAllText(p,"one");var time=File.GetLastWriteTimeUtc(p);using var t=New(p);Write(t,p,"new");
                File.WriteAllText(p,"two");File.SetLastWriteTimeUtc(p,time);Reject(()=>t.Publish(p));Check(File.ReadAllText(p)=="two");});
            Case("double_completion",p=>{using var t=New(p);Write(t,p,"new");t.Publish(p);Reject(()=>t.Publish(p));Check(File.ReadAllText(p)=="new");});
            Case("unexpected_second_rotation",p=>{using var t=New(p);t.ScheduleBackups();Reject(()=>t.ScheduleBackups());});
            Case("backup_failure_is_a_warning_after_verified_save",p=>{
                File.WriteAllText(p,"old"); Directory.CreateDirectory(Backup(p,1));
                using var t=New(p); Write(t,p,"new"); t.Publish(p); t.VerifyPublished();
                var previous=Directory.GetFiles(Path.GetDirectoryName(p),"*.previous").Single();
                Check(t.BackupWarning.Contains(previous));
                Check(File.ReadAllText(p)=="new" && File.ReadAllText(previous)=="old");
                Reject(()=>t.Publish(p));
            });
            Case("mid_rotation_failure_preserves_previous_save",p=>{
                File.WriteAllText(p,"old"); File.WriteAllText(Backup(p,4),"four");
                File.WriteAllText(Backup(p,2),"two"); Directory.CreateDirectory(Backup(p,3));
                using var t=New(p); Write(t,p,"new"); t.Publish(p);
                Check(t.BackupWarning!=null && File.ReadAllText(Backup(p,5))=="four");
                Check(File.ReadAllText(Directory.GetFiles(Path.GetDirectoryName(p),"*.previous").Single())=="old");
                t.VerifyPublished();
            });
            Case("slot_changed_during_backup_warning",p=>{
                File.WriteAllText(p,"old"); Directory.CreateDirectory(Backup(p,1));
                using var t=New(p); Write(t,p,"new"); t.Publish(p);
                File.WriteAllText(p,"other"); Reject(t.VerifyPublished);
                Check(File.ReadAllText(p)=="other");
            });
            Case("primary_failure_is_never_a_backup_warning",p=>{
                using var t=New(p); Write(t,p,"new"); File.WriteAllText(p,"other");
                Reject(()=>t.Publish(p)); Reject(t.VerifyPublished);
                Check(t.BackupWarning==null && File.ReadAllText(p)=="other");
            });
        } finally { Directory.Delete(root,true); }
        Console.WriteLine($"Passed: {ok}, Failed: {failed}, Skipped: 0"); Environment.ExitCode=failed>0?1:0;
    }
}

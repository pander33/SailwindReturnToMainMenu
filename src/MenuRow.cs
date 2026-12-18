using System;
using UnityEngine;
using HarmonyLib;

namespace Sailwind.ReturnToMenu
{
    internal sealed class ReturnPointer : GoPointerButton
    {
        internal Action Press;
        public override void OnActivate() { Press?.Invoke(); }
    }

    internal sealed class MenuRow
    {
        // Verified against the Sailwind 1.0.4 settings parchment. A whole extra row would overlap the
        // "save on quit" switch. These two equal-height hit areas stay inside its free column.
        internal const float Height = .64f, QuitOffset = -.045f, MenuOffset = .174f;
        internal readonly GameObject Root;
        private readonly GameObject quit;
        private readonly TextMesh text;
        private readonly Vector3 position,scale,labelScale;
        private MenuRow(GameObject o,GameObject q,TextMesh t,Vector3 qp,Vector3 qs)
        { Root=o; quit=q; text=t; position=qp; scale=qs; labelScale=t.transform.localScale; }
        internal static MenuRow Attach(StartMenu menu, Action clicked)
        {
            var q=WorldReset.Quit.GetValue(menu) as GameObject;
            var settings=WorldReset.SettingsPage.GetValue(menu) as GameObject;
            if (!q || !settings || q.transform != settings.transform.Find("_panel mid/button quit"))
                throw new NotSupportedException("The expected settings Quit Game row was not found.");
            var native=q.GetComponentsInChildren<StartMenuButton>(true);
            var buttonType=AccessTools.Field(typeof(StartMenuButton),"type");
            if (native.Length!=1 || !native[0].GetComponent<BoxCollider>() || buttonType==null ||
                (StartMenuButtonType)buttonType.GetValue(native[0])!=StartMenuButtonType.QuitMenu)
                throw new NotSupportedException("Unsupported native Quit Game button.");
            var pos=q.transform.localPosition; var scl=q.transform.localScale;
            var template=new GameObject("Return to Menu (template)");
            template.SetActive(false);
            GameObject o=null;
            try
            {
                o=UnityEngine.Object.Instantiate(q,template.transform,false);
                o.name="button return to main menu"; o.SetActive(false);
                var old=o.GetComponentInChildren<StartMenuButton>(true);
                var face=old.gameObject;
                UnityEngine.Object.DestroyImmediate(old);
                foreach(var c in face.GetComponents<Component>())
                    if (c && c.GetType().FullName=="cakeslice.Outline") UnityEngine.Object.DestroyImmediate(c);
                var replacement=face.AddComponent<ReturnPointer>();
                replacement.description="Save this voyage and return to the main menu."; replacement.Press=clicked;
                var label=o.GetComponentInChildren<TextMesh>(true);
                if (!label) throw new NotSupportedException("Native button label is missing.");
                label.text="Main Menu";
                label.transform.localScale=Vector3.Scale(label.transform.localScale,new Vector3(.82f,1.08f,1f));
                o.transform.SetParent(q.transform.parent,false);
                var scaled=Vector3.Scale(scl,new Vector3(1f,Height,1f));
                o.transform.localPosition=pos+Vector3.up*MenuOffset; o.transform.localScale=scaled;
                q.transform.localPosition=pos+Vector3.up*QuitOffset; q.transform.localScale=scaled;
                o.SetActive(q.activeSelf);
                if (!Physics.autoSyncTransforms) Physics.SyncTransforms();
                return new MenuRow(o,q,label,pos,scl);
            }
            catch
            {
                q.transform.localPosition=pos; q.transform.localScale=scl;
                if(o) { o.SetActive(false); UnityEngine.Object.Destroy(o); }
                throw;
            }
            finally { UnityEngine.Object.Destroy(template); }
        }
        internal void SetText(string s)
        {
            if(!text || text.text==s) return;
            text.text=s;
            // Fit longer status messages without changing either button's hit area.
            var size=labelScale;
            if(s.Length>14) size.x*=14f/s.Length;
            text.transform.localScale=size;
        }
        internal bool Visible => Root && Root.activeInHierarchy && quit && quit.activeInHierarchy && GameState.playing;
        internal void Unbind()
        {
            if (quit) { quit.transform.localPosition=position; quit.transform.localScale=scale; }
            if(Root) { Root.SetActive(false); UnityEngine.Object.Destroy(Root); }
        }
    }
}

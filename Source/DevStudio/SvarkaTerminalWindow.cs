using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SvarkaLib.DevStudio;
using UnityEngine;
using Verse;

namespace SvarkaLib.UI
{
    public class SvarkaTerminalWindow : Window
    {
        public override Vector2 InitialSize => new Vector2(900f, 620f);
        int tab;
        readonly List<string> logs = new List<string>(), files = new List<string>();
        List<string> logSnap = new List<string>();
        bool logDirty;
        string cmd = "", curFile = "", editBuf = "";
        Vector2 logScr, fileScr, editScr, guideScr;
        bool autoScr, focus = true;
        float editH = 500f;

        public SvarkaTerminalWindow()
        {
            doCloseX = true;
            draggable = true;
            resizeable = true;
            closeOnAccept = false;
            preventCameraMotion = true;
            absorbInputAroundWindow = true;
            LogLine("[SvarkaLib] Terminal ready. Type 'help'.");
        }

        public override void DoWindowContents(Rect r)
        {
            Text.Font = GameFont.Small;
            string[] names = { " Terminal ", " File Editor ", " Guide " };
            float w = r.width / 3f;
            for (int i = 0; i < 3; i++)
            {
                GUI.color = tab == i ? new Color(0.98f, 0.45f, 0.09f) : Color.white;
                if (Widgets.ButtonText(new Rect(r.x + i * w, r.y, w - 4f, 30f), names[i]))
                {
                    tab = i;
                    if (i == 1) RefreshFiles();
                    if (i == 0) focus = true;
                }
            }
            GUI.color = Color.white;
            Rect b = new Rect(r.x, r.y + 36f, r.width, r.height - 36f);
            if (tab == 0) DrawTerm(b);
            else if (tab == 1) DrawEditor(b);
            else DrawGuide(b);
        }

        void DrawTerm(Rect r)
        {
            Rect box = new Rect(r.x, r.y, r.width, r.height - 72f);
            Rect inp = new Rect(r.x, box.yMax + 4f, r.width - 94f, 30f);
            Rect run = new Rect(inp.xMax + 4f, inp.y, 90f, 30f);
            Rect bar = new Rect(r.x, inp.yMax + 4f, r.width, 30f);

            Widgets.DrawBoxSolid(box, new Color(0.06f, 0.07f, 0.09f));
            bool needScroll = false;
            lock (logs)
            {
                if (logDirty)
                {
                    logSnap = new List<string>(logs);
                    logDirty = false;
                }
                if (autoScr)
                {
                    needScroll = true;
                    autoScr = false;
                }
            }

            float viewW = box.width - 20f;
            float totalH = 10f;
            for (int i = 0; i < logSnap.Count; i++)
                totalH += Text.CalcHeight(logSnap[i], viewW) + 2f;

            Rect view = new Rect(0, 0, viewW, Mathf.Max(box.height, totalH));
            Widgets.BeginScrollView(box.ContractedBy(4f), ref logScr, view);
            GUI.color = new Color(0.75f, 1f, 0.75f);

            float curY = 2f;
            for (int i = 0; i < logSnap.Count; i++)
            {
                float h = Text.CalcHeight(logSnap[i], viewW);
                if (curY + h >= logScr.y && curY <= logScr.y + box.height)
                    Widgets.Label(new Rect(4f, curY, viewW, h), logSnap[i]);
                curY += h + 2f;
            }

            GUI.color = Color.white;
            Widgets.EndScrollView();
            if (needScroll) logScr.y = Mathf.Max(0f, view.height - box.height);

            if (Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter))
            {
                RunCmd();
                Event.current.Use();
            }

            GUI.SetNextControlName("SvarkaTermInput");
            cmd = Widgets.TextField(inp, cmd);
            if (focus) { GUI.FocusControl("SvarkaTermInput"); focus = false; }

            if (Widgets.ButtonText(run, "Run")) RunCmd();

            float bw = bar.width / 5f;
            if (Widgets.ButtonText(new Rect(bar.x, bar.y, bw - 4f, 30f), "Paste")) { cmd += GUIUtility.systemCopyBuffer; focus = true; }
            if (Widgets.ButtonText(new Rect(bar.x + bw, bar.y, bw - 4f, 30f), "Copy Log")) GUIUtility.systemCopyBuffer = string.Join("\n", logSnap);
            if (Widgets.ButtonText(new Rect(bar.x + bw * 2, bar.y, bw - 4f, 30f), "Clear")) { lock (logs) { logs.Clear(); logDirty = true; } focus = true; }
            if (Widgets.ButtonText(new Rect(bar.x + bw * 3, bar.y, bw - 4f, 30f), "Check Tex")) LogLine(ModProjectEngine.CheckTextures());
            if (Widgets.ButtonText(new Rect(bar.x + bw * 4, bar.y, bw - 4f, 30f), "Build DLL")) ModProjectEngine.CompileCurrentProject(LogLine);
        }

        void RunCmd()
        {
            string s = cmd.Trim(); cmd = ""; focus = true;
            if (s.Length == 0) return;
            LogLine("> " + s);
            var p = s.Split(new[] { ' ' }, 2, StringSplitOptions.RemoveEmptyEntries);
            string h = p[0].ToLowerInvariant(), a = p.Length > 1 ? p[1].Trim() : "";
            if (h == "help") LogLine("Commands: help | clear | newmod <Name> | open <Folder> | add gun|armor|patch|incident|hook|comp|hediff | check textures | build");
            else if (h == "clear") { lock (logs) { logs.Clear(); logDirty = true; } }
            else if (h == "newmod") LogLine(ModProjectEngine.CreateModStructure(a == "" ? "MyNewMod" : a));
            else if (h == "open") LogLine(ModProjectEngine.OpenProject(a));
            else if (h == "add") LogLine(ModProjectEngine.AddTemplateFile(a == "patch" ? "1.7/Patches/Patches.xml" : $"1.7/Defs/Svarka_{a}.xml", a));
            else if (h == "check" && a.ToLowerInvariant() == "textures") LogLine(ModProjectEngine.CheckTextures());
            else if (h == "build") ModProjectEngine.CompileCurrentProject(LogLine);
            else LogLine("[ERROR] Unknown command. Type 'help'.");
        }

        void DrawEditor(Rect r)
        {
            if (string.IsNullOrEmpty(ModProjectEngine.CurrentProjectPath)) { Widgets.Label(r, "Create or open a mod in Terminal tab first."); return; }
            Rect left = new Rect(r.x, r.y, 240f, r.height);
            Rect right = new Rect(left.xMax + 6f, r.y, r.width - 246f, r.height - 36f);
            Rect bar = new Rect(right.x, right.yMax + 4f, right.width, 30f);

            Widgets.DrawBoxSolid(left, new Color(0.1f, 0.11f, 0.13f));
            Rect lv = new Rect(0, 0, left.width - 18f, Mathf.Max(left.height, files.Count * 26f + 10f));
            Widgets.BeginScrollView(left.ContractedBy(4f), ref fileScr, lv);
            for (int i = 0; i < files.Count; i++)
            {
                string rel = files[i].Substring(ModProjectEngine.CurrentProjectPath.Length).TrimStart('\\', '/');
                if (Widgets.ButtonText(new Rect(0, i * 26f, lv.width, 24f), rel))
                {
                    try
                    {
                        curFile = files[i];
                        editBuf = File.ReadAllText(curFile);
                        editH = CalcEditorHeight(editBuf);
                    }
                    catch (Exception ex) { LogLine($"[ERROR] {ex.Message}"); }
                }
            }
            Widgets.EndScrollView();

            Rect tv = new Rect(0, 0, right.width - 20f, Mathf.Max(right.height, editH));
            Widgets.BeginScrollView(right, ref editScr, tv);
            string updated = Widgets.TextArea(tv, editBuf);
            if (updated != editBuf) { editBuf = updated; editH = CalcEditorHeight(editBuf); }
            Widgets.EndScrollView();

            float bw = bar.width / 4f;
            if (Widgets.ButtonText(new Rect(bar.x, bar.y, bw - 4f, 30f), "Paste")) { editBuf += GUIUtility.systemCopyBuffer; editH = CalcEditorHeight(editBuf); }
            if (Widgets.ButtonText(new Rect(bar.x + bw, bar.y, bw - 4f, 30f), "Copy")) GUIUtility.systemCopyBuffer = editBuf;
            if (Widgets.ButtonText(new Rect(bar.x + bw * 2, bar.y, bw - 4f, 30f), "Save") && curFile != "")
            {
                try
                {
                    File.WriteAllText(curFile, editBuf, new UTF8Encoding(false));
                    LogLine($"[OK] Сохранено: {Path.GetFileName(curFile)}");
                }
                catch (Exception ex) { LogLine($"[ERROR] {ex.Message}"); }
            }
            if (Widgets.ButtonText(new Rect(bar.x + bw * 3, bar.y, bw - 4f, 30f), "Refresh")) RefreshFiles();
        }

        void DrawGuide(Rect r)
        {
            string g = "COMMANDS:\n" +
                       "• newmod MyMod — create mod folder on Desktop\n" +
                       "• open MyMod — open mod folder\n" +
                       "• add gun / armor / patch / incident — add XML template\n" +
                       "• add hook / comp / hediff — add C# script template\n" +
                       "• check textures — verify PNG files for <texPath>\n" +
                       "• build — compile DLL via .NET 10 SDK\n\n" +
                       "SVARKALIB TAGS:\n" +
                       "• Patch: SvarkaPatchSet / Math / Remove / IfModLoaded / Copy / ReplaceText / Texture\n" +
                       "• Content: SvarkaBulletExtension / SmartArmorExtension / SmartBuildingExtension / SmartItemExtension / SmartPawnExtension / SvarkaIncidentExtension / SvarkaLayoutExtension / FactionInjectExtension";
            Rect v = new Rect(0, 0, r.width - 20f, 480f);
            Widgets.BeginScrollView(r, ref guideScr, v);
            Widgets.Label(v, g);
            Widgets.EndScrollView();
        }

                void RefreshFiles()
        {
            files.Clear();
            if (Directory.Exists(ModProjectEngine.CurrentProjectPath))
                files.AddRange(Directory.GetFiles(ModProjectEngine.CurrentProjectPath, "*.*", SearchOption.AllDirectories)
                    .Where(f => f.EndsWith(".xml") || f.EndsWith(".cs") || f.EndsWith(".csproj")));
        }

        static float CalcEditorHeight(string text) =>
            Mathf.Max(500f, (text?.Count(c => c == '\n') ?? 0) * 20f + 80f);

        void LogLine(string line)
        {
            lock (logs)
            {
                logs.Add(line);
                if (logs.Count > 250) logs.RemoveAt(0);
                logDirty = true;
                autoScr = true;
            }
        }
    }
}

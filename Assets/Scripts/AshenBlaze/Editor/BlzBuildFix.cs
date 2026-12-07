using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 打包相关的修正：
/// ① 早期留下的 MainMenu.unity 里只有一个已经找不到脚本的空对象，它被排在构建列表第一位，
///    所以导出的游戏一启动就是黑屏。这里统一改成「Battle.unity 是唯一启动场景」。
/// ② 顺手提供一个一键打包的菜单，输出到工程外层的 Build 目录。
/// </summary>
[InitializeOnLoad]
public static class BlzBuildFix
{
    const string BattleScene = "Assets/Scenes/Battle.unity";
    const string FixedKey = "blz_build_scenes_fixed_v1";

    static BlzBuildFix()
    {
        EditorApplication.delayCall += FixOnLoad;
    }

    static void FixOnLoad()
    {
        if (EditorPrefs.GetBool(FixedKey, false)) return;
        FixScenes(false);
        EditorPrefs.SetBool(FixedKey, true);
    }

    [MenuItem("Tools/Ashen Blaze/② 修复打包场景列表")]
    public static void FixMenu()
    {
        FixScenes(true);
    }

    static void FixScenes(bool verbose)
    {
        var scenes = EditorBuildSettings.scenes;

        bool ok = scenes.Length > 0 && scenes[0].enabled && scenes[0].path == BattleScene && scenes.Length == 1;
        if (ok)
        {
            if (verbose) Debug.Log("[灰烬之焰] 打包场景列表已经是对的：只有 Battle.unity。");
            return;
        }

        // 主菜单其实就在 Battle 场景里（GameManager 默认进菜单页），
        // 旧的 MainMenu.unity 已经废弃，必须从构建列表里去掉，否则启动即黑屏。
        var list = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(BattleScene, true) };
        foreach (var s in scenes)
        {
            if (string.IsNullOrEmpty(s.path)) continue;
            if (s.path == BattleScene) continue;
            if (s.path.Contains("MainMenu")) continue;
            list.Add(new EditorBuildSettingsScene(s.path, s.enabled));
        }

        EditorBuildSettings.scenes = list.ToArray();
        Debug.Log("[灰烬之焰] 已修复打包场景列表：现在只打包 " + BattleScene + "（旧的 MainMenu.unity 已排除）。");
    }

    [MenuItem("Tools/Ashen Blaze/③ 一键打包 Windows")]
    public static void BuildWindows()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("[灰烬之焰] 先退出 Play 模式再打包。");
            return;
        }

        FixScenes(true);

        string root = Directory.GetParent(Application.dataPath).FullName;   // 工程根目录
        string outPath = Path.Combine(root, "Build", "TheAshenBlaze.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(outPath));

        var opts = new BuildPlayerOptions
        {
            scenes = new[] { BattleScene },
            locationPathName = outPath,
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };

        var report = BuildPipeline.BuildPlayer(opts);
        var sum = report.summary;
        if (sum.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            Debug.Log("[灰烬之焰] 打包完成：" + outPath + "（" + (sum.totalSize / 1024f / 1024f).ToString("0.0") + " MB）");
        else
            Debug.LogError("[灰烬之焰] 打包失败：" + sum.result + "，错误 " + sum.totalErrors + " 个，看控制台。");
    }
}

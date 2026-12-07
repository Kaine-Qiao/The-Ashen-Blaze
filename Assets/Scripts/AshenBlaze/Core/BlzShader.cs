using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 找工程里自己写的着色器。
/// 只靠 Shader.Find 的话，打包时没有被任何材质引用的着色器会被剔除，
/// 到了 build 里就变成 null（曾经导致士兵创建时崩在 new Material(null)）。
/// 所以统一放到 Assets/Resources/Shaders 下，用 Resources.Load 兜底，永远不会被剔除。
/// </summary>
public static class BlzShader
{
    static readonly Dictionary<string, Shader> cache = new Dictionary<string, Shader>();

    /// <param name="name">不带路径和前缀，例如 "FlatBlock"</param>
    public static Shader Find(string name)
    {
        Shader s;
        if (cache.TryGetValue(name, out s) && s != null) return s;

        s = Resources.Load<Shader>("Shaders/" + name);
        if (s == null) s = Shader.Find("AshenBlaze/" + name);
        if (s == null) s = Shader.Find("Unlit/Color");   // 内置兜底，保证不会返回 null
        if (s == null) s = Shader.Find("Standard");

        cache[name] = s;
        return s;
    }
}

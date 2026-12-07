// 像素块面着色器：只保留平涂 + 硬边分档明暗，没有高光、没有渐变、没有光照贴图。
// 每个立方体的每个面是一整块纯色，明暗只有固定几档，观感接近像素画的色块。
Shader "AshenBlaze/FlatBlock"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 100

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wn  : TEXCOORD0;
            };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.wn  = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // 固定的斜上方主光（从镜头这一侧偏左上打过来，保证正面不会变最暗）
                float3 L = normalize(float3(-0.35, 0.75, -0.55));
                float d = dot(normalize(i.wn), L);

                // 只分四档，硬切，不做插值
                float s;
                if (d > 0.68)      s = 1.00;   // 顶面
                else if (d > 0.30) s = 0.84;   // 正面
                else if (d > -0.10) s = 0.70;  // 侧面
                else               s = 0.58;   // 背面

                fixed4 c = _Color;
                c.rgb *= s;
                c.a = 1;
                return c;
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}

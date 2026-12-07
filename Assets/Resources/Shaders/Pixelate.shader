Shader "AshenBlaze/Pixelate"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Levels ("Color Levels", Float) = 20
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Levels;

            fixed4 frag (v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);

                // 有限色阶：把颜色压成若干档，做出老游戏的调色板感
                float levels = max(4.0, _Levels);
                c.rgb = floor(c.rgb * levels + 0.5) / levels;

                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}

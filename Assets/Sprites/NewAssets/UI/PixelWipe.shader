// Màn che bằng các ô vuông lớn dần, dùng khi chuyển cảnh (LoadingScreen).
Shader "Game/PixelWipe"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Progress ("Progress", Range(0, 1)) = 0
        _Cells ("Cells", Vector) = (24, 13.5, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };

            float _Progress;
            float4 _Cells;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 grid = i.uv * _Cells.xy;
                float2 cell = floor(grid) / _Cells.xy;
                // Ô ở góc dưới trái đầy trước, lan chéo lên góc trên phải
                float size = saturate(_Progress * 2.0 - (cell.x + cell.y) * 0.5);
                float2 d = abs(frac(grid) - 0.5) * 2.0;
                clip(size - max(d.x, d.y) - 0.0001 + step(0.999, size));
                return i.color;
            }
            ENDCG
        }
    }
}

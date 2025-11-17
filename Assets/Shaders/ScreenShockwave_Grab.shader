Shader "Custom/ScreenShockwaveDebug"
{
    Properties
    {
        _Radius   ("Radius", Range(0, 2))    = 0
        _Strength ("Strength", Range(0, 1))  = 1
        _Tint     ("Tint", Color)            = (1,0,0,0.5)
    }

    SubShader
    {
        Tags
        {
            "RenderType"="Transparent"
            "Queue"="Transparent"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv  : TEXCOORD0;
            };

            float _Radius;
            float _Strength;
            float4 _Tint;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = v.uv;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float2 uv = i.uv;
                float2 c  = uv - 0.5;
                float d   = max(abs(c.x), abs(c.y));      // square radius

                // ring band around _Radius
                float band = saturate(1.0 - abs(d - _Radius) * 40.0);

                float alpha = band * _Tint.a * _Strength;
                float3 color = _Tint.rgb;

                return float4(color, alpha);
            }
            ENDCG
        }
    }
}

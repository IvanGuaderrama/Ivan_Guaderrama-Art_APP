Shader "Unlit/ChromaKeyMobile"
{
    Properties
    {
        _MainTex ("Video Texture", 2D) = "white" {}
        _ChromaColor ("Key Color", Color) = (0,1,0,1) // verde
        _Threshold ("Hue Width", Range(0,0.5)) = 0.08 // qué tan cerca del tono del key
        _Tolerance ("Feather", Range(0,0.25)) = 0.04  // suavizado del borde
        _SatMin ("Sat Min (gate)", Range(0,1)) = 0.35 // evita comerse tonos poco saturados
        _ValMin ("Val Min (gate)", Range(0,1)) = 0.15 // evita comerse sombras/oscuros
        _Despill ("Despill Strength", Range(0,1)) = 0.40
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        LOD 100

        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;

            float4 _ChromaColor;
            float  _Threshold;
            float  _Tolerance;
            float  _SatMin;
            float  _ValMin;
            float  _Despill;

            struct appdata {
                float4 vertex : POSITION;
                float2 uv     : TEXCOORD0;
            };

            struct v2f {
                float2 uv  : TEXCOORD0;
                float4 pos : SV_POSITION;
            };

            v2f vert (appdata v){
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv  = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            // RGB -> HSV (0..1)
            float3 rgb2hsv(float3 c){
                float4 K = float4(0., -1./3., 2./3., -1.);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));

                float d = q.x - min(q.w, q.y);
                float e = 1e-10;
                float h = abs(q.z + (q.w - q.y) / (6.*d + e));
                float s = d / (q.x + e);
                float v = q.x;
                return float3(h, s, v);
            }

            float4 frag (v2f i) : SV_Target
            {
                float4 col = tex2D(_MainTex, i.uv);

                // HSV del pixel y del color clave
                float3 hsv = rgb2hsv(col.rgb);
                float3 key = rgb2hsv(_ChromaColor.rgb);

                // Distancia de TONO (hue) con wrap (0..1)
                float dh = abs(hsv.x - key.x);
                dh = min(dh, 1.0 - dh);

                // Máscara por tono (1 = muy verde)
                float hueWidth = _Threshold;
                float feather  = max(_Tolerance, 1e-5);
                float hueMask  = 1.0 - smoothstep(hueWidth - feather, hueWidth + feather, dh);

                // Puertas por saturación y valor (evita comerse pieles/sombras)
                float satGate = smoothstep(_SatMin, _SatMin + 0.1, hsv.y);
                float valGate = smoothstep(_ValMin, _ValMin + 0.1, hsv.z);

                // Fuerza final del key
                float keyStrength = saturate(hueMask * satGate * valGate);

                // Alpha = 1 - key
                float alpha = saturate(1.0 - keyStrength);

                // Despill a lo largo del color clave (más natural que bajar G fijo)
                float3 kdir = normalize(_ChromaColor.rgb + 1e-5);
                float proj  = dot(col.rgb, kdir);
                col.rgb = col.rgb - (kdir * proj) * (_Despill * keyStrength);

                return float4(col.rgb, alpha);
            }
            ENDCG
        }
    }
}

// Color solido para todas las figuras que crea el codigo.
// Esta en Resources para que Unity lo incluya SIEMPRE en la APK: el
// material por defecto usa Standard, que no viajaba y salia rosa.
// No depende de luces de la escena: el sombreado de cada cara va aqui.
Shader "Cubitos/Solido"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            fixed4 _Color;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO // los dos ojos en Quest
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                // Arriba claro, lados medios, abajo oscuro: da volumen.
                half3 n = normalize(i.normal);
                half shade = saturate(0.88h + 0.12h * n.y + 0.08h * n.x);
                return fixed4(_Color.rgb * shade, 1);
            }
            ENDCG
        }
    }
}

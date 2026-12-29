// Draws a texture from above around a center on all surfaces facing up. Everything else is transparent.
Shader "Custom/SelectionIndicatorShader"
{
    Properties
    {
        _MainTex("Texture", 2D) = "white" {}
        _Radius("Radius", Float) = 0.5
        _MaxHeightDifference("Max height difference to center", Float) = 1.2
        // _Center is set by SelectionIndicator.cs
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+1" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Radius;
            float _MaxHeightDifference;
            float4 _Center;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 relativePos : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.relativePos = mul(unity_ObjectToWorld, vertex).xyz - _Center.xyz;
                o.normal = UnityObjectToWorldNormal(normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(i.normal.y - 0.01);
                clip(_MaxHeightDifference - abs(i.relativePos.y));
                clip(_Radius - max(abs(i.relativePos.x), abs(i.relativePos.z)));

                return tex2D(_MainTex, i.relativePos.xz / (2 * _Radius) + 0.5);
            }
            ENDCG
        }
    }
}

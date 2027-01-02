// Draws a texture from above on all surfaces facing up, either repeated on every node or once over an area. Everything else is transparent.
Shader "Custom/NodeOverlayShader"
{
    Properties
    {
        // All set by NodeOverlay.cs
        _MainTex("Texture", 2D) = "white" {}
        _Color("Color", Color) = (1, 1, 1, 1)
        _Area("Area (x, z, size x, size z)", Vector) = (0, 0, 1, 1)
        [Toggle] _IsRepeated("Is texture repeated", Float) = 1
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
            fixed4 _Color;
            float4 _Area;
            float _IsRepeated;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            v2f vert(float4 vertex : POSITION, float3 normal : NORMAL)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.uv = (mul(unity_ObjectToWorld, vertex).xz - _Area.xy) / _Area.zw;
                o.normal = UnityObjectToWorldNormal(normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                clip(i.normal.y - 0.01);
                if (_IsRepeated == 0) clip(0.5 - max(abs(i.uv.x - 0.5), abs(i.uv.y - 0.5)));

                return tex2D(_MainTex, i.uv) * _Color;
            }
            ENDCG
        }
    }
}

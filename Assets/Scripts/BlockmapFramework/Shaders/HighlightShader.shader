// Draws a pulsing tint over something that is already drawn. Every pixel is only tinted once, no matter how many faces are behind each other.
Shader "Custom/HighlightShader"
{
    Properties
    {
        _Color("Color", Color) = (1,0.85,0.15,1)
        _MinStrength("Min Strength", Range(0,1)) = 0.2
        _MaxStrength("Max Strength", Range(0,1)) = 0.45
        _PulseDuration("Pulse Duration (seconds)", Float) = 1.2
    }

    SubShader
    {
        Tags { "Queue" = "Transparent+2" "RenderType" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Cull Off // Graphics.DrawMesh shows mirrored models inside out
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha
            Offset -1, -1

            Stencil
            {
                Ref 1
                Comp NotEqual
                Pass Replace
            }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            float _MinStrength;
            float _MaxStrength;
            float _PulseDuration;

            float4 vert(float4 vertex : POSITION) : SV_POSITION
            {
                return UnityObjectToClipPos(vertex);
            }

            fixed4 frag() : SV_Target
            {
                float pulse = 0.5 + 0.5 * sin(_Time.y * UNITY_TWO_PI / _PulseDuration);
                return fixed4(_Color.rgb, lerp(_MinStrength, _MaxStrength, pulse));
            }
            ENDCG
        }
    }
}

Shader "CursorDash/AdCountdown"
{
    Properties
    {
        [HideInInspector] _MainTex ("Texture", 2D) = "white" {}
        _Progress ("Watched fraction", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Progress;

            fixed4 frag(v2f_img input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                const float radius = 0.85;
                const float halfStroke = 0.052;
                float dist = length(p);
                float aa = max(fwidth(dist), 0.001);
                float trackDistance = abs(dist - radius);
                float track = saturate(0.5 + (halfStroke - trackDistance) / aa);

                // Zero is twelve o'clock. Pixels outside the swept angle meet the nearest round end cap.
                float watched = saturate(_Progress);
                float angle = frac(atan2(p.x, p.y) / (2.0 * UNITY_PI) + 1.0);
                float2 end = radius * float2(sin(watched * 2.0 * UNITY_PI), cos(watched * 2.0 * UNITY_PI));
                float capDistance = min(length(p - float2(0, radius)), length(p - end));
                float arcDistance = angle <= watched ? trackDistance : capDistance;
                float arc = watched > 0 ? saturate(0.5 + (halfStroke - arcDistance) / aa) : 0;
                fixed3 color = lerp(fixed3(0.055, 0.08, 0.10), fixed3(0.32, 0.38, 0.41), track);
                color = lerp(color, fixed3(0.40, 0.94, 0.87), arc);
                return fixed4(color, saturate(0.5 + (0.99 - dist) / aa));
            }
            ENDCG
        }
    }
}

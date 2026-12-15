// A flat colour for a small 3D mesh in the HUD (the GPS sign), always drawn on top of the scene (ZTest Always), like
// ProCommVR/UI Overlay for the canvases: a wall between the eyes and the sign never cuts it off.
// Faces that turn away from the eye get a little darker (Edge Shade), so the raised rim and arrow and their bevels read
// as 3D without lights. Parts of one sign draw in order through the render queue of their material (plate, rim, arrow).
// _Alpha fades the whole part (set per renderer with a property block, the shared material stays the same).
Shader "ProCommVR/Mesh Overlay"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Alpha ("Alpha", Range(0, 1)) = 1
        _EdgeShade ("Edge Shade", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags
        {
            "Queue"="Overlay"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
        }

        Cull Back
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #pragma multi_compile_instancing

            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float shade : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            fixed4 _Color;
            float _Alpha;
            float _EdgeShade;

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.vertex = UnityObjectToClipPos(v.vertex);
                float3 normal = normalize(UnityObjectToWorldNormal(v.normal));
                float3 toEye = normalize(WorldSpaceViewDir(v.vertex));
                o.shade = lerp(1.0 - _EdgeShade, 1.0, saturate(dot(normal, toEye)));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return fixed4(_Color.rgb * i.shade, _Color.a * _Alpha);
            }
            ENDCG
        }
    }
}

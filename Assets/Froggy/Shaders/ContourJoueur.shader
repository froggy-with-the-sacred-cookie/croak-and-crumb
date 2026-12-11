// Le contour à la couleur du joueur (repérage des rivales, choix de Florent du 11/12/2026) : une coque poussée le long
// des normales d'une largeur constante à l'écran (part de la hauteur d'écran), dessinée sans lumière ni brouillard pour
// rester lisible de loin. Posée sur un double du contour du modèle (ReperageJoueurs), derrière le trait noir : de près on
// voit le trait noir puis la couleur, de loin la couleur seule.
Shader "Froggy/ContourJoueur"
{
    Properties
    {
        _BaseColor ("Couleur", Color) = (1, 0.6, 0, 1)
        _Largeur ("Largeur (part de la hauteur d'écran)", Float) = 0.0026
        _LargeurMax ("Largeur maximale (m)", Float) = 0.25
        _Sens ("Sens des normales (-1 : coque retournée)", Float) = -1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachées", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ContourJoueur"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull [_Cull]
            ZWrite On
            ZTest LEqual

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float _Largeur, _LargeurMax, _Sens, _Cull;
            CBUFFER_END

            struct Entree { float4 position : POSITION; float3 normale : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Sortie { float4 position : SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };

            Sortie Sommet(Entree e)
            {
                Sortie s;
                UNITY_SETUP_INSTANCE_ID(e);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
                float3 monde = TransformObjectToWorld(e.position.xyz);
                float3 normale = normalize(TransformObjectToWorldNormal(e.normale)) * _Sens;
                // la hauteur d'écran, en mètres, à cette profondeur : 2 w / P[1][1] (perspective) ; P[1][1] est négatif
                // quand URP rend dans une texture retournée (mesuré le 11/12/2026 : sans abs, la coque rentrait dans le corps)
                float profondeur = TransformWorldToHClip(monde).w;
                float pousse = min(_LargeurMax, _Largeur * 2.0 * profondeur / max(1e-4, abs(UNITY_MATRIX_P[1][1])));
                s.position = TransformWorldToHClip(monde + normale * pousse);
                return s;
            }

            half4 Pixel(Sortie s) : SV_Target { return half4(_BaseColor.rgb, 1); }
            ENDHLSL
        }
    }
}

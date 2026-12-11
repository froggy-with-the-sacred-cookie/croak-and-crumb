// La silhouette d'une rivale cachée derrière le décor (repérage des rivales, choix de Florent du 11/12/2026) : dessinée
// par-dessus tout, mais seulement là où quelque chose se tient devant elle d'au moins _Ecart mètres (lu dans la
// profondeur de la caméra) : son propre bras devant son corps ne compte pas. Hachures à sa couleur, pour ne pas la
// confondre avec une Froggy à découvert. Le pochoir (bit 128) évite qu'un bras et le corps cachés se superposent.
// Deuxième version (11/12/2026, « pas hyper visible » sur l'herbe) : le bord en couleur pleine, cerné d'encre comme les
// jetons du HUD, et l'intérieur éclairci : elle tranche par la valeur (clair / foncé), pas seulement par la teinte.
Shader "Froggy/SilhouetteJoueur"
{
    Properties
    {
        _BaseColor ("Couleur", Color) = (1, 0.6, 0, 1)
        _Opacite ("Opacité", Range(0, 1)) = 0.55
        _Ecart ("Écart minimal devant elle (m)", Float) = 0.35
        _Hachures ("Pas des hachures (pixels en 1080p)", Float) = 9
        _Encre ("Encre du bord", Color) = (0.12, 0.23, 0.16, 1)
        _Bord ("Début du bord plein (0 à 1)", Range(0, 1)) = 0.55
        _BordEncre ("Début du trait d'encre (0 à 1)", Range(0, 1)) = 0.86
        [Enum(UnityEngine.Rendering.CullMode)] _Cull ("Faces cachées", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" }
        Pass
        {
            Name "SilhouetteJoueur"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull [_Cull]
            ZWrite Off
            ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil
            {
                Ref 128
                ReadMask 128
                WriteMask 128
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Sommet
            #pragma fragment Pixel
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Encre;
                float _Opacite, _Ecart, _Hachures, _Cull, _Bord, _BordEncre;
            CBUFFER_END

            struct Entree { float4 position : POSITION; float3 normale : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Sortie
            {
                float4 position : SV_POSITION;
                float profondeur : TEXCOORD0;
                float3 normale : TEXCOORD1;
                float3 vers : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Sortie Sommet(Entree e)
            {
                Sortie s;
                UNITY_SETUP_INSTANCE_ID(e);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(s);
                float3 monde = TransformObjectToWorld(e.position.xyz);
                s.position = TransformWorldToHClip(monde);
                s.profondeur = s.position.w;
                s.normale = TransformObjectToWorldNormal(e.normale);
                s.vers = GetWorldSpaceViewDir(monde);
                return s;
            }

            half4 Pixel(Sortie s) : SV_Target
            {
                float2 uv = s.position.xy / _ScaledScreenParams.xy;
                float devant = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                clip(s.profondeur - _Ecart - devant);   // rien devant elle (ou elle-même) : pas de silhouette
                // le bord de la silhouette (la normale de biais par rapport au regard) : couleur pleine, puis encre
                float bord = 1.0 - abs(dot(normalize(s.normale), normalize(s.vers)));
                if (bord > _BordEncre) return half4(_Encre.rgb, 0.95);
                if (bord > _Bord) return half4(_BaseColor.rgb, 0.95);
                float pas = max(2.0, _Hachures * _ScaledScreenParams.y / 1080.0);
                float raie = step(0.5, frac((s.position.x + s.position.y) / pas));
                half3 clair = lerp(_BaseColor.rgb, 1.0, 0.35);
                return half4(lerp(clair, _BaseColor.rgb, raie), _Opacite * lerp(0.7, 1.0, raie));
            }
            ENDHLSL
        }
    }
}

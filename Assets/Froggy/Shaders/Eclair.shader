// Le trait d'un éclair au loin (VueOrage, 12 décembre 2026). Sans brouillard : la brume de la pluie s'arrête à 105 m et
// l'aurait effacé. Couleur au-delà de 1, pour que le bloom le fasse rayonner ; l'alpha vient du LineRenderer.
Shader "Froggy/Eclair"
{
    Properties
    {
        [HDR] _Couleur ("Couleur", Color) = (2.6, 3.0, 4.2, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Couleur;
            CBUFFER_END

            struct Entree { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 couleur : COLOR; };
            struct Sortie { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 couleur : COLOR; };

            Sortie vert(Entree e)
            {
                Sortie s;
                s.positionCS = TransformObjectToHClip(e.positionOS.xyz);
                s.uv = e.uv;
                s.couleur = e.couleur;
                return s;
            }

            half4 frag(Sortie s) : SV_Target
            {
                half v = abs(s.uv.y * 2 - 1);
                half coeur = smoothstep(0.55, 0.25, v), bord = (1 - v) * (1 - v) * 0.4;
                return half4(_Couleur.rgb, s.couleur.a * saturate(coeur + bord));
            }
            ENDHLSL
        }
    }
}

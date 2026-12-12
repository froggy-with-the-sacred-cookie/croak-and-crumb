// La pluie et la neige qui tombent (12 décembre 2026) : un nuage de petits quads qui se replie autour de la caméra qui
// dessine. Tout est calculé ici : rien à simuler, aucune traînée quand la caméra court, et n'importe quelle caméra le voit.
// - Chaque sommet porte la place de sa goutte dans la boîte (0-1) ; la chute est un décalage accumulé par VueMeteo.
// - La pluie est un trait couché sur sa vitesse (le flou de mouvement de l'œil) ; un flocon est un point qui flotte.
// - Une goutte plus fine qu'un pixel s'élargit et s'efface d'autant : sinon elle scintille au loin.
// - Rien tout près de la caméra (Froggy reste lisible), rien au bord de la boîte, rien sous la surface de l'étang.
Shader "Froggy/Precipitation"
{
    Properties
    {
        _Couleur ("Couleur", Color) = (0.86, 0.93, 1, 0.5)
        _Boite ("Boîte autour de la caméra (m)", Vector) = (22, 12, 22, 0)
        _Vitesse ("Vitesse (m/s)", Vector) = (0, -11, 0, 0)
        _Decalage ("Chute accumulée (m)", Vector) = (0, 0, 0, 0)
        _Largeur ("Largeur (m)", Float) = 0.012
        _Longueur ("Longueur du trait (m) ; 0 : flocon", Float) = 0.55
        _Flottement ("Flottement du flocon (m)", Float) = 0
        _Quantite ("Quantité", Range(0, 1)) = 0
        _Pres ("Début et fin du fondu tout près (m)", Vector) = (0.9, 2.2, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+50" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Bruit.hlsl"
            #include "Meteo.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Couleur;
                float4 _Boite, _Vitesse, _Decalage, _Pres;
                float _Largeur, _Longueur, _Flottement, _Quantite;
            CBUFFER_END

            struct Entree { float3 graine : POSITION; float2 coin : TEXCOORD0; float2 hasard : TEXCOORD1; };
            struct Sortie { float4 positionCS : SV_POSITION; float2 coin : TEXCOORD0; half alpha : TEXCOORD1; half brouillard : TEXCOORD2; };

            Sortie vert(Entree e)
            {
                Sortie s;
                float3 cam = _WorldSpaceCameraPos;
                float3 devant = -UNITY_MATRIX_V[2].xyz;
                devant.y = 0;
                devant = normalize(devant + float3(0, 0, 1e-4));
                float3 centre = cam + devant * _Boite.x * 0.3;   // surtout devant : derrière, personne ne regarde

                // la place de la goutte, repliée dans la boîte (chacune a son allure)
                float3 p = e.graine * _Boite.xyz + _Decalage.xyz * lerp(0.82, 1.18, e.hasard.x);
                float3 rel = p - centre;
                rel -= _Boite.xyz * round(rel / _Boite.xyz);
                float3 pw = centre + rel;
                float phase = e.hasard.x * 40;
                pw.x += sin(_Time.y * (0.9 + e.hasard.y) + phase) * _Flottement;
                pw.z += cos(_Time.y * (0.7 + e.hasard.x) + phase * 1.7) * _Flottement;

                float3 bord = abs(rel / _Boite.xyz);
                float dist = distance(pw, cam);
                float alpha = 1 - smoothstep(0.36, 0.5, max(bord.x, max(bord.y, bord.z)));
                alpha *= smoothstep(_Pres.x, _Pres.y, dist);
                alpha *= step(_FroggyNiveauEau, pw.y);
                alpha *= smoothstep(0, 0.06, _Quantite - e.hasard.y);

                float pixel = dist * 2 / (abs(UNITY_MATRIX_P[1][1]) * _ScreenParams.y);
                float voulue = _Largeur * lerp(0.7, 1.4, frac(e.hasard.x * 7.3));
                float largeur = max(voulue, pixel * 1.3);
                alpha *= sqrt(voulue / largeur);
                float montre = step(0.004, alpha);               // quad replié sur lui-même : rien à remplir

                float3 vers = normalize(cam - pw);
                if (_Longueur > 0)
                {
                    float3 axe = normalize(_Vitesse.xyz);
                    float3 cote = normalize(cross(axe, vers) + 1e-5);
                    pw += (cote * e.coin.x * largeur * 0.5 + axe * e.coin.y * _Longueur * 0.5 * lerp(0.7, 1.3, e.hasard.y)) * montre;
                }
                else pw += (UNITY_MATRIX_V[0].xyz * e.coin.x + UNITY_MATRIX_V[1].xyz * e.coin.y) * largeur * 0.5 * montre;

                s.positionCS = TransformWorldToHClip(pw);
                s.coin = e.coin;
                s.alpha = alpha * _Couleur.a;
                s.brouillard = ComputeFogFactor(s.positionCS.z);
                return s;
            }

            half4 frag(Sortie s) : SV_Target
            {
                half forme = _Longueur > 0
                    ? (1 - s.coin.x * s.coin.x) * smoothstep(-1, 0.6, s.coin.y) * (1 - smoothstep(0.85, 1, s.coin.y))   // la tête est claire, la queue s'efface
                    : 1 - smoothstep(0.55, 1, length(s.coin));
                half3 c = _Couleur.rgb * (0.7 + 0.3 * GetMainLight().color);
                return half4(MixFog(c, s.brouillard), s.alpha * forme);
            }
            ENDHLSL
        }
    }
}

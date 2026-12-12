// Les modèles taillés et peints de Froggy (Tools/blender) : la couleur est dans les sommets, en sRGB, avec une lumière
// douce déjà peinte. Ce shader éclaire par-dessus, doucement (pas d'ombre dure sur les facettes), reçoit les ombres et le
// brouillard. L'ambiante est un dégradé ciel / sol réglé sur le matériau, en attendant la DA du jardin.
// _Flotter > 0 : ce qui flotte (nénuphars, fleurs) houle sur place et penche vers le vent, retenu par sa tige ; chaque
// instance a sa phase, tirée de sa position. Seul le dessin bouge : la collision reste où elle est.
// La météo (Meteo.hlsl, 12 décembre 2026) : mouillé, flaques et neige posée ; à zéro, le rendu d'avant.
Shader "Froggy/CouleurSommet"
{
    Properties
    {
        _Teinte ("Teinte", Color) = (1, 1, 1, 1)
        _Ciel ("Ambiante venue du ciel", Color) = (0.62, 0.70, 0.80, 1)
        _Sol ("Ambiante venue du sol", Color) = (0.40, 0.38, 0.32, 1)
        _Douceur ("Douceur de la lumière", Range(0, 1)) = 0.45
        _Flotter ("Flotter (0 : immobile)", Range(0, 2)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Bruit.hlsl"
            #include "Meteo.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Teinte;
                half4 _Ciel;
                half4 _Sol;
                half _Douceur;
                half _Flotter;
            CBUFFER_END

            struct Entree { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 couleur : COLOR; };
            struct Sortie
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                half brouillard : TEXCOORD2;
                half4 couleur : COLOR;
            };

            float3 Flotter(float3 pw)
            {
                float3 pivot = TransformObjectToWorld(float3(0, 0, 0));
                float h = Hachage1(floor(pivot.xz * 7.13));           // phase propre à chaque instance
                float t = _Time.y;
                float2 d = pw.xz - pivot.xz;
                float a = sin(t * 0.23 + h * 40.0) * 0.05 * _Flotter;  // lacet : va-et-vient de ±3° autour de la tige
                float ca = cos(a), sa = sin(a);
                float2 dr = float2(d.x * ca - d.y * sa, d.x * sa + d.y * ca);
                float2 vent = FroggyDirectionVent() * (0.3 + _FroggyVent.z);
                float houle = (sin(t * 1.1 + h * 6.283) * 0.6 + sin(t * 1.9 + h * 17.0) * 0.4) * 0.012 * _Flotter;
                float pente = sin(t * 0.8 + h * 9.0 + dot(pivot.xz, vent) * 0.4) * 0.02 * _Flotter;
                return float3(pivot.x + dr.x, pw.y + houle + dot(dr, vent) * pente, pivot.z + dr.y);
            }

            Sortie vert(Entree e)
            {
                Sortie s;
                float3 pw = TransformObjectToWorld(e.positionOS.xyz);
                if (_Flotter > 0) pw = Flotter(pw);
                s.positionWS = pw;
                s.positionCS = TransformWorldToHClip(pw);
                s.normalWS = TransformObjectToWorldNormal(e.normalOS);
                s.brouillard = ComputeFogFactor(s.positionCS.z);
                s.couleur = e.couleur;
                return s;
            }

            half4 frag(Sortie s) : SV_Target
            {
                half3 n = normalize(s.normalWS);
                Light soleil = GetMainLight(TransformWorldToShadowCoord(s.positionWS));
                half l = saturate((dot(n, soleil.direction) + _Douceur) / (1 + _Douceur));
                half3 albedo = s.couleur.rgb * _Teinte.rgb;
                #if !defined(UNITY_COLORSPACE_GAMMA)
                    albedo = SRGBToLinear(albedo);   // les couleurs de sommets arrivent en sRGB, telles que peintes
                #endif
                half3 ambiante = lerp(_Sol.rgb, _Ciel.rgb, n.y * 0.5 + 0.5) * FroggyAmbianteMeteo();

                float2 grain = fwidth(s.positionWS.xz);
                // mouillé : plus foncé (le dessus surtout, les murs à peine) ; neige : posée par-dessus
                half mouille = _FroggyMeteo.y * step(_FroggyNiveauEau, s.positionWS.y);
                albedo *= lerp(1, lerp(0.85, 0.58, saturate(n.y)), mouille);
                half neige = FroggyNeigePosee(s.positionWS, n);
                albedo = lerp(albedo, half3(0.80, 0.86, 0.93), neige);
                // le verglas passe par-dessus la neige : de la glace bleue ourlée de givre
                half2 glace = _Flotter > 0 ? half2(0, 0) : (half2)FroggyVerglas(s.positionWS, n);
                half2 dessin = 0;
                if (glace.x > 0.001)
                {
                    dessin = FroggyDessinGlace(s.positionWS);
                    half3 bleu = lerp(half3(0.22, 0.50, 0.66), half3(0.33, 0.63, 0.76), BruitValeur(s.positionWS.xz * 1.3));
                    bleu = lerp(bleu, half3(0.72, 0.88, 0.96), dessin.x * 0.55);
                    albedo = lerp(albedo, bleu, glace.x);
                }
                albedo = lerp(albedo, half3(0.90, 0.95, 1.0), glace.y * 0.9);
                half3 lumiere = soleil.color * l * soleil.shadowAttenuation;
                half3 c = albedo * (lumiere + ambiante);

                if (mouille > 0.01)
                {
                    float3 v = GetWorldSpaceNormalizeViewDir(s.positionWS);
                    half luit = pow(saturate(dot(n, normalize(soleil.direction + v))), 60);
                    c += lumiere * luit * 0.35 * mouille * (1 - neige);
                    if (_Flotter <= 0)
                    {
                        // une flaque : bord net, reflet du ciel plus fort en rasant, et les ronds de la pluie
                        half flaque = FroggyFlaque(s.positionWS, n) * (1 - neige);
                        half rasant = pow(1 - saturate(v.y), 3);
                        half3 ciel = lerp(_Ciel.rgb, FroggyCielCouvert(), _FroggyCouvert.a);
                        half3 eau = lerp(c * 0.55, ciel, 0.12 + 0.55 * rasant);   // sombre de près : le sol se voit à travers
                        eau += FroggyRondsDePluie(s.positionWS.xz, grain, _FroggyMeteo.x) * 0.22;
                        c = lerp(c, eau, flaque * 0.9);
                    }
                }
                if (glace.x > 0.001)
                {
                    // lisse : elle rend le ciel en rasant, le soleil en éclat, et porte ses reflets en biais
                    float3 v = GetWorldSpaceNormalizeViewDir(s.positionWS);
                    half rasant = pow(1 - saturate(v.y), 3);
                    half3 ciel = lerp(_Ciel.rgb, FroggyCielCouvert(), _FroggyCouvert.a);
                    half lisse = glace.x * (1 - glace.y);
                    c = lerp(c, ciel * half3(0.62, 0.86, 1.0), rasant * 0.4 * lisse);   // bleuté : en ciel pur, elle se perdait au loin dans la neige
                    c += (dessin.y * 0.22 * ciel + lumiere * pow(saturate(dot(n, normalize(soleil.direction + v))), 120) * 0.6) * lisse;
                }
                return half4(MixFog(c, s.brouillard), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
}

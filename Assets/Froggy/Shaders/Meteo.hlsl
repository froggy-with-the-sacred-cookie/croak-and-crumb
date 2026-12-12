// La météo à l'écran, partagée par les shaders du jardin (12 décembre 2026, skill tech-art : une cause, plusieurs effets).
// Une seule source : AmbianceMeteo pose ces globales chaque image. À zéro (hors partie, éditeur, calme) : le rendu d'avant.
// À inclure après Bruit.hlsl.
#ifndef FROGGY_METEO
#define FROGGY_METEO

float4 _FroggyMeteo;      // x : pluie qui tombe ; y : mouillé ; z : neige qui tombe ; w : neige au sol (0-1)
float4 _FroggyCouvert;    // rgb : la couleur du ciel couvert (linéaire) ; a : couvert (0-1)
float _FroggyNiveauEau;   // la surface de l'étang : dessous, ni neige ni mouillé
#define FROGGY_PLAQUES 16             // ReglesVerglas.Max
float4 _FroggyPlaques[FROGGY_PLAQUES]; // les plaques de verglas : xyz centre, w rayon
float4 _FroggyGivre;      // x : givre des plaques (0-1) ; y : combien de plaques
float4 _FroggyEclair;     // xyz : d'où vient l'éclair ; w : sa lueur, déjà dosée par « Flashs »

// Ce que le temps couvert retire à la lumière venue du ciel (plus froide, plus faible).
// L'éclair l'allume d'un coup : la caméra regarde le sol, c'est là que la foudre se voit.
float3 FroggyAmbianteMeteo()
{
    return lerp(float3(1, 1, 1), float3(0.74, 0.82, 0.94), _FroggyCouvert.a) + float3(0.55, 0.65, 0.95) * _FroggyEclair.w;
}

// Le ciel couvert tel que l'eau et la glace le renvoient, éclair compris.
float3 FroggyCielCouvert() { return _FroggyCouvert.rgb + float3(0.55, 0.65, 0.95) * _FroggyEclair.w; }

// Ronds de pluie : trois grilles de tailles différentes ; dans chaque case, une goutte tombe, son rond grandit et
// s'efface, puis la suivante tombe ailleurs. « pluie » : la part des cases touchées. Effacé au loin (sinon ça grouille).
// « grain » : fwidth(p), calculé par l'appelant hors de toute branche.
float FroggyRondsDePluie(float2 p, float2 grain, float pluie)
{
    float loin = saturate(1.3 - max(grain.x, grain.y) * 14);
    if (pluie <= 0.001 || loin <= 0) return 0;
    float s = 0;
    for (int k = 0; k < 3; k++)
    {
        float taille = 0.42 + 0.2 * k;
        float2 q = p / taille + float2(17.3, 9.1) * k;
        float2 c = floor(q), f = frac(q) - 0.5;
        float h = Hachage1(c + 3.1 * k);
        float t = _Time.y * (1.0 + 0.6 * h) + h * 7;
        float cycle = fmod(floor(t), 97), age = frac(t);
        float2 centre = (Hachage2(c + cycle * 1.37) - 0.5) * 0.3;
        float tombe = step(Hachage1(c * 1.7 + cycle * 0.73), pluie * 0.85);
        float d = length(f - centre), r = age * 0.33, e = 0.025 + 0.03 * age;
        float rond = (1 - smoothstep(0, e, abs(d - r))) + 0.5 * (1 - smoothstep(0, e, abs(d - r * 0.5)));
        s += tombe * rond * (1 - age) * (1 - age);
    }
    return s * loin;
}

// La part de neige posée ici : elle prend par plaques, d'abord sur le plat, jamais sous l'étang ni sous un surplomb.
float FroggyNeigePosee(float3 pw, float3 n)
{
    if (_FroggyMeteo.w <= 0.001) return 0;
    float2 p = pw.xz + pw.y * 0.31;
    float plaques = BruitValeur(p * 0.9) * 0.6 + BruitValeur(p * 4.3) * 0.4;
    float prise = _FroggyMeteo.w * 1.4 - plaques - (1 - saturate(n.y)) * 1.5;
    return smoothstep(0, 0.12, prise) * step(_FroggyNiveauEau, pw.y);
}

// Les flaques : le plat seulement, là où un bruit creuse le sol ; bord net (c'est lui qui dit « eau »). Petites et rares
// exprès : grandes et bleues, elles se prenaient pour l'étang, où l'on nage (vu sur capture, 12 décembre 2026).
float FroggyFlaque(float3 pw, float3 n)
{
    float creux = BruitValeur(pw.xz * 0.95 + 31.7) * 0.72 + BruitValeur(pw.xz * 2.9) * 0.28;
    float seuil = lerp(1.0, 0.71, _FroggyMeteo.y);
    return smoothstep(seuil, seuil + 0.03, creux) * smoothstep(0.93, 0.98, n.y) * step(0.02, _FroggyMeteo.y);
}

// Le verglas ici : x, la glace (0-1, bord net qui ondule) ; y, son ourlet de givre blanc. Le vrai disque, celui qui fait
// glisser, est celui de ReglesVerglas : le bord dessiné reste à 0,2 m autour.
float2 FroggyVerglas(float3 pw, float3 n)
{
    if (_FroggyGivre.x <= 0.001) return 0;
    float ondule = (BruitValeur(pw.xz * 1.9) - 0.5) * 0.55 + (BruitValeur(pw.xz * 6.1) - 0.5) * 0.18;
    float dedans = -10;   // m vers l'intérieur de la plaque la plus proche
    int nb = min((int)_FroggyGivre.y, FROGGY_PLAQUES);
    for (int i = 0; i < nb; i++)
    {
        float4 p = _FroggyPlaques[i];
        float d = p.w * smoothstep(0, 1, _FroggyGivre.x) - length(pw.xz - p.xz);
        d = abs(pw.y - p.y) < 0.35 ? d : -10;
        dedans = max(dedans, d);
    }
    dedans += ondule * 0.6;
    float plat = smoothstep(0.85, 0.95, n.y);
    return float2(smoothstep(0, 0.05, dedans), smoothstep(-0.10, -0.02, dedans) * (1 - smoothstep(0.10, 0.34, dedans))) * plat;
}

// Le dessin de la glace : des fêlures fines et des reflets en biais. Ils la disent sans la couleur (skill accessibilite) :
// ni la neige, ni les flaques, ni l'étang n'en ont. x : fêlures ; y : reflets.
float2 FroggyDessinGlace(float3 pw)
{
    float2 v = Voronoi(pw.xz * 0.62, 0);
    float felure = 1 - smoothstep(0.015, 0.05, v.y - v.x);
    float biais = dot(pw.xz, float2(0.8, 0.6)) + (BruitValeur(pw.xz * 0.7) - 0.5) * 0.5;
    float bande = abs(frac(biais * 0.42) - 0.5);
    float fine = abs(frac(biais * 0.42 + 0.17) - 0.5);
    float coupe = smoothstep(0.35, 0.5, BruitValeur(pw.xz * 0.55 + 11.3));
    return float2(felure, (smoothstep(0.10, 0.07, bande) + smoothstep(0.045, 0.02, fine)) * coupe);
}

#endif

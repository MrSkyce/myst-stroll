float hash21(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float valueNoise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(hash21(i), hash21(i + float2(1, 0)), f.x), lerp(hash21(i + float2(0, 1)), hash21(i + 1), f.x), f.y);
}
float fbm(float2 p)
{
    float s = 0, a = .5;
    for (int i = 0; i < 5; i++) { s += a * valueNoise(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p); a *= .5; }
    return s;
}

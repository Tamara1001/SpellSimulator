// Circulo magico del logo del menu principal: lo gira (alrededor del centro de la imagen, sin deformar aunque no sea
// cuadrada) y lo borra donde la mascara del titulo es opaca, para que las lineas del circulo no pasen por detras de las
// letras. Lo dibuja MainMenu con Graphics.Blit en una RenderTexture que usa de fondo un VisualElement (UI Toolkit no
// tiene mascaras de imagen). Va en Resources para que entre al build.
Shader "Hidden/SpellSimulator/LogoCircle"
{
    Properties
    {
        _MainTex ("Circle", 2D) = "black" {}
        _MaskTex ("Title mask (opaque = hide circle)", 2D) = "black" {}
        _Angle ("Angle (radians)", Float) = 0
        _Aspect ("Width / height", Float) = 1
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _MaskTex;
            float _Angle;
            float _Aspect;

            fixed4 frag(v2f_img i) : SV_Target
            {
                // Rotacion en espacio de pixeles (x escalado por el aspecto) para que el circulo siga redondo.
                float2 p = i.uv - 0.5;
                p.x *= _Aspect;
                float s = sin(_Angle), c = cos(_Angle);
                p = float2(c * p.x - s * p.y, s * p.x + c * p.y);
                p.x /= _Aspect;
                float2 uv = p + 0.5;
                fixed4 circle = tex2D(_MainTex, uv);
                float inside = step(0, uv.x) * step(uv.x, 1) * step(0, uv.y) * step(uv.y, 1);
                circle.a *= inside;
                circle.a *= 1 - tex2D(_MaskTex, i.uv).a;
                return circle;
            }
            ENDCG
        }
    }
}

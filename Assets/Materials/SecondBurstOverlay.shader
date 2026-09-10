Shader "UI/SecondBurstOverlay"
{
    Properties
    {
        _Color ("Overlay Color", Color) =
            (0.25, 0.25, 0.25, 0.75)

        _SquareSize ("Square Size", Range(0.1, 1.0)) =
            0.75

        _Softness ("Edge Softness", Range(0.0, 0.2)) =
            0.03

        _Aspect ("Viewport Aspect", Float) =
            1.0
    }


    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }


        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always

        Blend SrcAlpha OneMinusSrcAlpha


        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag

            #include "UnityCG.cginc"


            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };


            struct v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
            };


            fixed4 _Color;

            float _SquareSize;

            float _Softness;

            // =====================================
            // ★ 这一行之前漏掉了
            // =====================================

            float _Aspect;


            v2f vert(appdata v)
            {
                v2f o;

                o.vertex =
                    UnityObjectToClipPos(v.vertex);

                o.uv =
                    v.uv;

                return o;
            }


            fixed4 frag(v2f i) : SV_Target
            {
                // =====================================
                // 1. UV 中心化
                // =====================================

                float2 centered =
                    i.uv - 0.5;


                // =====================================
                // 2. 使用统一尺寸源传入的 Aspect
                //
                // 不再写死：
                // 420 / 356
                // =====================================

                float aspect =
                    _Aspect;


                // =====================================
                // 3. 修正 X
                // =====================================

                if (aspect > 0.0001)
                {
                    centered.x *=
                        aspect;
                }


                // =====================================
                // 4. 计算距离中心
                // =====================================

                float distanceFromCenter =
                    max(
                        abs(centered.x),
                        abs(centered.y)
                    );


                // =====================================
                // 5. SquareSize
                // =====================================

                float halfSize =
                    _SquareSize * 0.5;


                // =====================================
                // 6. 计算幕布遮罩
                // =====================================

                float mask =
                    smoothstep(
                        halfSize - _Softness,
                        halfSize + _Softness,
                        distanceFromCenter
                    );


                // =====================================
                // 7. 幕布颜色
                // =====================================

                fixed4 result =
                    _Color;

                result.a *= mask;


                return result;
            }


            ENDCG
        }
    }
}
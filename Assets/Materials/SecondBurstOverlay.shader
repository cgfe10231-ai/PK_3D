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
                // 1. 把 UV 的中心移动到 0
                // =====================================

                float2 centered =
                    i.uv - 0.5;


                // =====================================
                // 2. SecondBurstOverlay 的实际比例
                //
                // 你的 Overlay：
                //
                // Width  = 420
                // Height = 356
                //
                // 420 / 356 = 1.179775
                // =====================================

                float aspect =
                    420.0 / 356.0;


                // =====================================
                // 3. 修正 X
                //
                // UV 本身是 1 × 1。
                //
                // 但你的 UI 是 420 × 356。
                //
                // 所以必须把 X 按实际比例修正。
                // =====================================

                centered.x /= aspect;


                // =====================================
                // 4. 计算距离中心的距离
                //
                // X 和 Y 现在使用同一个实际尺度。
                //
                // max() 会形成正方形。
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
                // 6. 计算洞
                //
                // 中间：
                // mask = 0
                //
                // 外围：
                // mask = 1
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
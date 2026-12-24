// 功能：为四种绳索共用的配置面板显示中文参数名。
// 使用位置：Unity 编辑器中的 RopeData 资产，无需挂载。
// 负责：提供中文标签、单位与提示，沿用原有序列化字段及绘制控件。
// 不负责：更改默认值、自动改写配置、处理输入、运动或状态切换。
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(RopeData)), CanEditMultipleObjects]
public sealed class RopeDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        SerializedProperty field = serializedObject.GetIterator();
        bool enterChildren = true;
        while (field.NextVisible(enterChildren))
        {
            enterChildren = false;
            using (new EditorGUI.DisabledScope(field.propertyPath == "m_Script"))
            {
                string label = ChineseLabel(field);
                EditorGUILayout.PropertyField(field, new GUIContent(label, field.tooltip), true);
            }
        }
        serializedObject.ApplyModifiedProperties();
    }

    private static string ChineseLabel(SerializedProperty field)
    {
        switch (field.name)
        {
            case "m_Script": return "脚本";
            case nameof(RopeData.ropeName): return "绳索名称";
            case nameof(RopeData.ropeType): return "绳索类型";
            case nameof(RopeData.ropeLength): return "绳长（米）";
            case nameof(RopeData.pullForce): return "牵引力";
            case nameof(RopeData.damping): return "阻尼";
            case nameof(RopeData.elasticity): return "弹性系数（秒⁻²）";
            case nameof(RopeData.launchWindupTime): return "牵引力建立时间（秒）";
            case nameof(RopeData.shortReelSpeed): return "收绳速度（米/秒）";
            case nameof(RopeData.basicLowestPointVelocityRetain): return "基础绳最低点速度保留比例";
            // case nameof(RopeData.steeringDuration): return "转向绳持续时间（秒）";
            case nameof(RopeData.steeringMaxAngle): return "最大累计转向角度（度）";
            case nameof(RopeData.steeringVerticalBrake):
                return "竖直惯性制动加速度（米/秒²）";
            case nameof(RopeData.launchDuration): return "弹射绳持续时间（秒）";
            case nameof(RopeData.shortDuration): return "短绳持续时间（秒）";
            case nameof(RopeData.trainingPreviewDuration): return "训练路线预测时间（秒）";
            case nameof(RopeData.totalVelocityRetain): return "速度保留比例";
            case nameof(RopeData.minimumForwardSpeed): return "最低前向速度（米/秒）";
            case nameof(RopeData.gravityScale): return "重力倍率";
            case nameof(RopeData.gravityPhaseCurve): return "阶段重力倍率曲线";
            case nameof(RopeData.minLengthPadding): return "最小绳长余量（米）";
            case nameof(RopeData.chainEnterBoostMultiplier): return "连续入绳补速倍率";
            case nameof(RopeData.chainReconnectWindow): return "连续入绳时限（秒）";
            case nameof(RopeData.swingControl): return "左右转向强度（A/D）";
            case nameof(RopeData.steeringTurnRate): return "最大转向角速度（度/秒）";
            case nameof(RopeData.steeringRadiusCurve): return "速度与转向半径曲线";
            case nameof(RopeData.canBreak): return "允许断裂";
            case nameof(RopeData.breakAngle): return "断裂角度（度）";
            default: return field.displayName;
        }
    }
}

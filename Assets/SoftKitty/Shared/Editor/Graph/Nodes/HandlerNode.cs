using UnityEngine;
using UnityEditor.Experimental.GraphView;
using UnityEngine.UIElements;
using UnityEditor;
using System.Collections.Generic;
using System;

namespace SoftKitty
{
    public class HandlerNode : CustomNodeEditor
    {
        private Handler m_data;
        public Handler data => m_data;
        public HandlerNode(Handler _handler)
        {
            m_data = _handler;
        }
        private Label StateHintLabel;
        private IntegerField TicksField;
        void TickUp()
        {
            if (TicksField.value < 30)
                TicksField.value++;
        }

        void TickDown()
        {
            if (TicksField.value > 2)
                TicksField.value--;
        }

        public override void Init()
        {
            titleIcon.style.backgroundImage = new StyleBackground(mainDataObject.NodeIconSprites[1]);
            titleContainer.style.backgroundColor = new StyleColor(new Color(0.2F, 0.4F, 0.2F, 1F));

            VisualTreeAsset uiAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/SoftKitty/Shared/Editor/Graph/UXML/HandlerNode.uxml");
            baseSettings = uiAsset.Instantiate();
            baseSettings.style.width = 250;
            baseSettings.style.height = 50;
            StateHintLabel = baseSettings.Q<Label>("StateHint");
            baseSettings.Q<DropdownField>("Type").choices.Clear();
            baseSettings.Q<DropdownField>("Type").choices.AddRange(mainDataObject.HandlerClassNames);
            baseSettings.Q<DropdownField>("Type").index = mainDataObject.HandlerClassNames.IndexOf(m_data.ClassName);
            baseSettings.Q<DropdownField>("Type").value = m_data.ClassName;
            baseSettings.Q<DropdownField>("Type").RegisterValueChangedCallback(x =>
            {
                m_data.ClassName = x.newValue;
                DeleteAllCustomPort(m_data, 1);
                m_data.ResetInputPortSetting();
                LoadClassInterface(m_data, "Handler", 0);
            });
            baseSettings.Q<DropdownField>("StateType").choices.Clear();
            baseSettings.Q<DropdownField>("StateType").choices.AddRange(Enum.GetNames(typeof(HandlerStateType)));
            baseSettings.Q<DropdownField>("StateType").index = (int)m_data.StateType;
            baseSettings.Q<DropdownField>("StateType").value = m_data.StateType.ToString();
            baseSettings.Q<DropdownField>("StateType").RegisterValueChangedCallback(x =>
            {
                m_data.StateType = (HandlerStateType)((DropdownField)x.target).index;
                FormatStateType();
                RefreshExpandedState();
            });
            baseSettings.Q<Button>("TickUp").clicked += TickUp;
            baseSettings.Q<Button>("TickDown").clicked += TickDown;

            TicksField = baseSettings.Q<IntegerField>("Ticks");
            TicksField.value = m_data.xTimeCount;
            TicksField.RegisterValueChangedCallback(x =>
            {
                if (x.newValue < 2 || x.newValue > 30)
                {
                    TicksField.value = Mathf.Clamp(x.newValue, 2, 30);
                    m_data.xTimeCount = TicksField.value;
                }
                else
                {
                    m_data.xTimeCount = x.newValue;
                }
            });
            extensionContainer.Add(baseSettings);
            FormatStateType();

            m_data.ResetInputPortSetting();
            LoadClassInterface(m_data, "Handler",0);
            RefreshExpandedState();
        }

        private void FormatStateType()
        {
            switch (m_data.StateType)
            {
                case HandlerStateType.Default:
                    StateHintLabel.text = "When the condition matches, it will output 'true' to the trigger for 1 time.";
                    break;
                case HandlerStateType.Every_X_Time:
                    StateHintLabel.text = "Every X times of the condition matches, it will output 'true' to the trigger for 1 time.";
                    break;
                case HandlerStateType.Keep_1_Frame:
                    StateHintLabel.text = "When the condition matches, it will output 'true' to the trigger during 1 frame.";
                    break;
                case HandlerStateType.Keep_5_Frame:
                    StateHintLabel.text = "When the condition matches, it will output 'true' to the trigger during 5 frames.";
                    break;
                case HandlerStateType.Keep_1_Second:
                    StateHintLabel.text = "When the condition matches, it will output 'true' to the trigger during 1 second.";
                    break;
                case HandlerStateType.Switch:
                    StateHintLabel.text = "When the condition matches, it will switch to 'true' untill the reset of the trigger.";
                    break;
            }
            TicksField.style.display = m_data.StateType == HandlerStateType.Every_X_Time ? DisplayStyle.Flex : DisplayStyle.None;
            baseSettings.style.height = m_data.StateType== HandlerStateType.Every_X_Time?180:150;
            
        }

    }
}

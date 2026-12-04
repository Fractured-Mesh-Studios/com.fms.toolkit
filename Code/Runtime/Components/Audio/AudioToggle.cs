using CoreEngine;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class AudioToggle : AudioBase
    {
        [Header("On [Active]")]
        [SerializeField][Range(0, 3)] private float m_onPitch = 1;
        [SerializeField][Range(0, 1)] private float m_onVolume = 1;
        [SerializeField] private AudioClip m_onClip;
        
        [Header("Off [Inactive]")]
        [SerializeField][Range(0, 3)] private float m_offPitch = 1;
        [SerializeField][Range(0, 1)] private float m_offVolume = 1;
        [SerializeField] private AudioClip m_offClip;

        private List<Toggle> m_toggle = new List<Toggle>();
        
        public override void OnEnableSafe()
        {
            m_toggle = root.Query<Toggle>().ToList();

            foreach (var toggle in m_toggle) 
            {
                toggle.RegisterValueChangedCallback(OnValueChanged);
            }
        }

        public override void OnDisableSafe()
        {
            foreach (var toggle in m_toggle)
            {
                toggle.UnregisterValueChangedCallback(OnValueChanged);
            }
        }

        private void OnValueChanged(ChangeEvent<bool> evt)
        {
            if (m_onClip && evt.newValue)
            {
                audioSource.volume = m_onVolume;
                audioSource.pitch = m_onPitch;
                audioSource.PlayOneShot(m_onClip);
            }

            if (m_offClip && !evt.newValue) 
            {
                audioSource.volume = m_offVolume;
                audioSource.pitch = m_offPitch;
                audioSource.PlayOneShot(m_offClip);
            }
        }

       
    }
}

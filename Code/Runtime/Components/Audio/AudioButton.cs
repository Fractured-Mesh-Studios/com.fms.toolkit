using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace UI
{
    public class AudioButton : AudioBase
    {
        private List<Button> buttons = new List<Button>();

        [Header("Click")]
        [SerializeField] private AudioClip m_click;
        [SerializeField][Range(-3,3)]private float m_clickPitch = 1;

        [Header("Press / Release")]
        [SerializeField]private AudioClip m_press;
        [SerializeField][Range(-3,3)]private float m_pressPitch = 1;
        [SerializeField]private AudioClip m_release;
        [SerializeField][Range(-3,3)]private float m_releasePitch = 1;

        [Header("Hover")]
        [SerializeField][Range(0,0.3f)] private float m_lockTime = 0.05f;
        [Header("Hover Enter")]
        [SerializeField]private AudioClip m_enter;
        [SerializeField][Range(-3,3)]private float m_enterPitch = 1;
        [Header("Hover Exit")]
        [SerializeField]private AudioClip m_exit;
        [SerializeField][Range(-3,3)]private float m_exitPitch = 1;

        private bool m_lockedHover = false;

        public override void OnEnableSafe()
        {
            buttons = root.Query<Button>().ToList();

            foreach(var btn in buttons)
            {
                btn.RegisterCallback<ClickEvent>(OnClick);
                btn.RegisterCallback<PointerEnterEvent>(OnEnter);
                btn.RegisterCallback<PointerLeaveEvent>(OnExit);
                btn.RegisterCallback<PointerDownEvent>(OnPressed);
                btn.RegisterCallback<PointerUpEvent>(OnReleased);
            }
        }

        public override void OnDisableSafe()
        {
            foreach (var btn in buttons)
            {
                btn.UnregisterCallback<ClickEvent>(OnClick);
                btn.UnregisterCallback<PointerEnterEvent>(OnEnter);
                btn.UnregisterCallback<PointerLeaveEvent>(OnExit);
                btn.UnregisterCallback<PointerDownEvent>(OnPressed);
                btn.UnregisterCallback<PointerUpEvent>(OnReleased);
            }
        }

        #region Events
        private void OnClick(ClickEvent evt)
        {
            if (m_click)
            {
                audioSource.pitch = m_clickPitch;
                audioSource.PlayOneShot(m_click);
            }
        }

        // Press / Release
        private void OnPressed(PointerDownEvent evt)
        {
            if (m_press)
            {
                audioSource.pitch = m_pressPitch;
                audioSource.PlayOneShot(m_press);
            }
        }

        private void OnReleased(PointerUpEvent evt)
        {
            if (m_release)
            {
                audioSource.pitch = m_releasePitch;
                audioSource.PlayOneShot(m_release);
            }
        }

        //Enter / Exit
        private void OnEnter(PointerEnterEvent evt)
        {
            if (m_enter && !m_lockedHover)
            {
                audioSource.pitch = m_enterPitch;
                audioSource.PlayOneShot(m_enter);

                StartCoroutine(OnHover());
            }
        }

        private void OnExit(PointerLeaveEvent evt)
        {
            if (m_exit && !m_lockedHover)
            {
                audioSource.pitch = m_exitPitch;
                audioSource.PlayOneShot(m_exit);
                
                StartCoroutine(OnHover());
            }
        }

        private IEnumerator OnHover() 
        {
            m_lockedHover = true;
            yield return new WaitForSecondsRealtime(m_lockTime);
            m_lockedHover = false;
        }
        #endregion
    }
}

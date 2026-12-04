using UnityEngine;

namespace UI
{
    
    public abstract class AudioBase : BaseFrameworkComponent
    {
        private AudioSource m_audioSource;
        protected AudioSource audioSource
        {
            get
            {
                if(!m_audioSource)
                    m_audioSource = transform.root.GetComponent<AudioSource>();
                if (!m_audioSource)
                    m_audioSource = transform.root.gameObject.AddComponent<AudioSource>();
                return m_audioSource;
            }
        }

    }
}

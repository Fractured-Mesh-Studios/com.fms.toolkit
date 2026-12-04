using CoreEngine;
using UnityEngine;

namespace UI
{
    public abstract class BaseFrameworkServices : BaseFrameworkComponent
    {
        //Notification
        private NotificationService m_notification;
        protected NotificationService notification
        {
            get
            {
                if (!m_notification)
                {
                    m_notification = ServiceLocator.GetService<NotificationService>();
                }

                return m_notification;
            }
        }

        //Popup
        private PopupService m_popup;
        protected PopupService popup
        {
            get
            {
                if (m_popup == null)
                {
                    m_popup = ServiceLocator.GetService<PopupService>();
                }
                return m_popup;
            }
        }

        //Spinner
        private SpinnerService m_spinner;
        protected SpinnerService spinner
        {
            get
            {
                if (m_spinner == null)
                {
                    m_spinner = ServiceLocator.GetService<SpinnerService>();
                }
                return m_spinner;
            }
        }
    }
}

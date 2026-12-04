using CoreEngine;
using LoggerEngine;

namespace UI
{
    public class SpinnerService : RegisteredService
    {
        private ISwitch m_spinner;
        protected ISwitch spinner
        {
            get
            {
                if (m_spinner == null)
                {
                    m_spinner = GetComponent<ISwitch>();
                    if (m_spinner == null)
                    {
                        DebugClient.LogError("Spinner component not found.");
                    }
                }
                return m_spinner;
            }
        }

        public override void Register()
        {
            ServiceLocator.Register(this);
        }

        public override void Unregister()
        {
            ServiceLocator.Unregister(this);
        }

        public void Show() { spinner.Enable(); }

        public void Hide() { spinner.Disable(); }
    }
}

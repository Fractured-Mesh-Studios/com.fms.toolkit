using System;
using UnityEngine;

namespace UI
{
    public class ModalManager : BaseManager
    {
        private ISwitch active;

        private void Start()
        {
            var modals = FindObjectsByType<BaseModal>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var modal in modals)
            {
                if (modal.isActiveAndEnabled)
                    modal.Disable();
            }
        }

        public void Open<Type>() where Type : BaseModal
        {
            active = FindAnyObjectByType<Type>(FindObjectsInactive.Include);

            active.Enable();
        }

        public void Close() 
        {
            if (active == null) return;

            active.Disable();
        }
    }
}

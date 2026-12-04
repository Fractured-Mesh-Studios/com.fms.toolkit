using UnityEngine;
using UnityEngine.Events;

namespace UI 
{
    public class ViewManagerEvent : MonoBehaviour
    {
        public UnityEvent OnNext = new UnityEvent();

        public UnityEvent OnPrev = new UnityEvent();
 
    }

}

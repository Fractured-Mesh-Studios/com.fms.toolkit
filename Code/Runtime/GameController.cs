using UnityEngine;

namespace UI
{
    [ExecuteInEditMode]
    public class GameController : BaseManager
    {
        public PopupService popupManager; // Arrastra el GameObject con PopupManager aquí
        public NotificationService notifManager;

        void Start()
        {

        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space)) 
            {
                notifManager.ShowNotification("Welcome", "You have entered the game world!", 2f);
            }

            if(Input.GetKeyDown(KeyCode.P)) 
            {
                popupManager.Show(
                    "Exit Game",
                    "Are you sure you want to quit? Your current game will not be saved.",
                    () => {
                        Debug.Log("Player confirmed exit!");
                        Application.Quit();
                    },
                    () => {
                        Debug.Log("Player cancelled exit.");
                    }
                );
            }
        }
    }
}
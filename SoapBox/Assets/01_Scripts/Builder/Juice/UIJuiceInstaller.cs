using UnityEngine;
using UnityEngine.UI;

namespace Soapbox.Builder.Juice
{
    /// <summary>
    /// Adds <see cref="UIButtonJuice"/> to every <see cref="Button"/> under this object at
    /// start, so all static toolbar/tab/swatch buttons get hover/press juice without wiring
    /// each one. (Dynamically spawned buttons carry the juice on their prefab instead.)
    /// </summary>
    public sealed class UIJuiceInstaller : MonoBehaviour
    {
        private void Start()
        {
            Button[] buttons = GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
                if (buttons[i].GetComponent<UIButtonJuice>() == null)
                    buttons[i].gameObject.AddComponent<UIButtonJuice>();
        }
    }
}

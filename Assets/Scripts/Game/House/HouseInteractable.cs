using UnityEngine;

namespace Okey.Game
{
    internal sealed class HouseInteractable : MonoBehaviour
    {
        public string Prompt;
        public System.Func<string> DynamicPrompt;
        public System.Action Use;
        public System.Func<bool> Available;
        public string CurrentPrompt => DynamicPrompt != null ? DynamicPrompt() : Prompt;
    }
}

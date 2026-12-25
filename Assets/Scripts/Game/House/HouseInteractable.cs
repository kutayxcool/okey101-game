using UnityEngine;

namespace Okey.Game
{
    internal sealed class HouseInteractable : MonoBehaviour
    {
        public string Prompt;
        public System.Func<string> DynamicPrompt;
        public System.Action Use;
        /// <summary>E'nin basılı tutulacağı süre (sn); null ya da 0: basınca hemen olur.</summary>
        public System.Func<float> Hold;
        /// <summary>Şu an yapılamıyorsa nedeni: yalnız yazı görünür, E çalışmaz.</summary>
        public System.Func<string> Blocked;
        public System.Func<bool> Available;
        public string CurrentPrompt => DynamicPrompt != null ? DynamicPrompt() : Prompt;
    }
}

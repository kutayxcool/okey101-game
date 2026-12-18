using UnityEngine;

namespace Okey.Game
{
    internal sealed class CeilingFan : MonoBehaviour
    {
        Transform blades;

        void Awake()
        {
            foreach (var part in GetComponentsInChildren<MeshRenderer>())
                if (part.name.EndsWith("_blades")) blades = part.transform;
        }

        void Update()
        {
            if (blades) blades.RotateAround(transform.position, Vector3.up, 42 * Time.deltaTime);
        }
    }
}

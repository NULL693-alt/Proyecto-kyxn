using System.Collections.Generic;
using UnityEngine;

namespace FrecuenciaKynx.Player
{
    /// <summary>
    /// Inventario simple para guardar tarjetas de acceso u objetos clave de las misiones.
    /// </summary>
    public class PlayerInventory : MonoBehaviour
    {
        private readonly HashSet<string> keycards = new HashSet<string>();

        public void AddKeycard(string keycardId)
        {
            if (!string.IsNullOrEmpty(keycardId))
            {
                keycards.Add(keycardId);
            }
        }

        public bool HasKeycard(string keycardId)
        {
            return keycards.Contains(keycardId);
        }
    }
}

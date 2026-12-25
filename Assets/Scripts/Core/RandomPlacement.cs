using UnityEngine;

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Al empezar la partida coloca este objeto en uno de los puntos, elegido al azar.
    /// </summary>
    public class RandomPlacement : MonoBehaviour
    {
        [SerializeField] private Transform[] spots;

        private void Awake()
        {
            if (spots.Length > 0) transform.position = spots[Random.Range(0, spots.Length)].position;
        }
    }
}

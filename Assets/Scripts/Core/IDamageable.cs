namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Interfaz para cualquier objeto que pueda recibir daño (jugador, enemigos, torretas, generadores).
    /// </summary>
    public interface IDamageable
    {
        void TakeDamage(float amount);
    }
}

namespace FrecuenciaKynx.Core
{
    /// <summary>
    /// Interfaz para dispositivos electrónicos que pueden desactivarse temporalmente con el EMP.
    /// </summary>
    public interface IEmpTarget
    {
        void DisableByEMP(float duration);
    }
}

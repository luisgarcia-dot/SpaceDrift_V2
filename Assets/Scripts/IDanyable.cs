// Cualquier cosa que pueda recibir daño (enemigos, obstáculos destructibles, la nave...)
// implementa esta interfaz. Así los proyectiles no necesitan saber qué tipo de objeto golpean.
public interface IDanyable
{
    void RecibirDanyo(int cantidad);
}

using System;

// Lo que necesita la barra de vida para mostrar a cualquier jefe (Radón, El Recolector...).
public interface IJefe
{
    string Nombre { get; }
    bool Activo { get; }
    float Porcentaje { get; }
    int Fase { get; }
    event Action<int> AlCambiarFase;
}

# SpaceDrift

Videojuego 2D en Unity (proyecto intermodular de 2º de DAM, Centre d'Estudis Roca).
La nave Centella se queda sin combustible en la misión B.L.V. y tiene que sobrevivir a tres oleadas
de anomalías espaciales hasta volver a la Tierra.

- **Oleada 1** · el cielo de la anomalía → jefe: los Hermanos Trasto
- **Oleada 2** · el planeta tóxico → jefe: Radón, el mutante
- **Oleada 3** · el último muro → jefe final: El Recolector
- Entre oleadas: la tienda de Trapo, el chatarrero (habilidades con la tecla E)

Escena principal: `Assets/Scenes/EscenaOleada1.unity`.
En el editor: F1–F5 y F8 saltan a cada parte, F6 da chatarra y F7 abre la tienda.

## Cómo trabajamos con Git

### Ramas
| Rama | Para qué |
|---|---|
| `main` | Todo el desarrollo. Recibe el merge de cada milestone **cuando pasa su fecha**. |
| `MS1`, `MS2`, `MS3` | Lo hecho durante cada milestone. Ahora mismo se trabaja en **`MS3`**. |
| `TascaN` | Una rama por tarea (`Tasca28`, `Tasca29`…), creada desde el milestone actual y fusionada en él. |

### Pasos para cada tarea
1. Ponerse en `MS3` y hacer **Pull** (traer lo último).
2. Crear la rama `TascaN` desde `MS3` (siguiente número libre; avisar en el grupo de qué número coges).
3. Trabajar y hacer commits pequeños: **un commit = una cosa**. Nunca un commit con varias funcionalidades.
4. Mensaje claro y real: qué se ha hecho (p. ej. `Menú: botón de instrucciones`).
5. Al acabar: **Push** de la rama, ponerse en `MS3`, **Pull**, merge de `TascaN` en `MS3` y **Push** de `MS3`.
6. Al pasar la fecha del milestone: merge de `MS3` en `main` y **Push**.

### Normas del enunciado
- Al menos **un commit por persona y día de clase** (si no, justificarlo ese día).
- Cada commit cuenta solo para quien lo hace: **cada uno sube su propio trabajo con su cuenta**.
- Repositorio público y **sin Git LFS** (no subir archivos enormes).

### Para no pelearnos con Unity
- **Nunca dos personas editando la misma escena a la vez.** Repartirse el trabajo por prefabs y scripts.
- Cerrar Unity (o guardar todo) antes de cambiar de rama o hacer merge.
- No se suben `Library/`, `Temp/`, `Logs/`, `UserSettings/` ni los archivos del sistema (`.DS_Store`): ya están en el `.gitignore`.

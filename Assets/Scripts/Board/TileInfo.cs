using UnityEngine;

public class TileInfo : MonoBehaviour
{
    //[Tooltip("Marque se esta casa é uma zona segura onde não ocorrem capturas.")]
    public bool isSafeSquare = false;

    //[Tooltip("ID global único para este tile no tabuleiro. Tiles que são a mesma casa física em caminhos diferentes devem ter o mesmo ID.")]
    public int globalTileId = -1;
}
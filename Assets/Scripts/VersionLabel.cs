using UnityEngine;
using UnityEngine.UI;

// Nomor versi kecil di sudut layar judul, diambil dari Project Settings.
[RequireComponent(typeof(Text))]
public class VersionLabel : MonoBehaviour
{
    private void Awake()
    {
        GetComponent<Text>().text = "v" + Application.version;
    }
}

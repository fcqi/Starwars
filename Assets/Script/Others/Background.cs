using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Background : MonoBehaviour
{
    
    [SerializeField] Vector2 scrollVelocity;

    Material backgroundMaterial;

    void Awake()
    {
        backgroundMaterial = GetComponent<Renderer>().material;
    }

    IEnumerator Start()
    {
        while (GameManager.GameState != GameState.GameOver)
        {
            backgroundMaterial.mainTextureOffset += scrollVelocity * Time.deltaTime;

            yield return null;
        }
    }

}

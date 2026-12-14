using UnityEngine;
using UnityEngine.AI;
using Madness.Mods;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class RutinDurakNoktasi : MonoBehaviour
{
    [SerializeField] private string durakId = "kutuphane_on_kapi";
    [SerializeField] private bool kutuphaneGirisiMi = false;
    [SerializeField] private float minBeklemeSaniye = 3f;
    [SerializeField] private float maxBeklemeSaniye = 8f;

    public string DurakId => durakId;
    public bool KutuphaneGirisiMi => kutuphaneGirisiMi;
    public float RastgeleBeklemeSuresi() => Random.Range(minBeklemeSaniye, Mathf.Max(minBeklemeSaniye, maxBeklemeSaniye));
}

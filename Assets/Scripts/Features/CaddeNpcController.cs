using UnityEngine;
using UnityEngine.AI;
using Madness.Mods;
using System;
using System.Collections.Generic;
using Random = UnityEngine.Random;

public class CaddeNpcController : MonoBehaviour, ISohbetHedefi, ISohbetDuraklatilabilir
{
    private enum Durum { Yuruyor, DuraktaBekliyor, Bitti }

    [SerializeField] private SpriteRenderer bodyRenderer;

    public NPCKimligi Kimlik { get; private set; }
    public Transform SohbetTransformuAl() => transform;

    private NavMeshAgent agent;
    private readonly Queue<Vector3> rotaKuyrugu = new Queue<Vector3>();
    private RutinDurakNoktasi hedeflenenDurak;
    private bool kutuphaneyeGirecekMi;
    private Transform kutuphaneKapiNoktasi;
    private Durum durum = Durum.Yuruyor;
    private float beklemeSayaci;
    private bool sohbetDuraklatildi;
    private bool sohbetBitti;
    private float sohbetSayaci;
    private Vector3 aktifHedef;

    public event Action<CaddeNpcController> OnCaddeTamamlandi;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (agent != null)
        {
            agent.updateRotation = false;
            agent.updateUpAxis = false;
        }
        if (bodyRenderer == null) bodyRenderer = GetComponentInChildren<SpriteRenderer>();
    }

    public void Baslat(NPCKimligi kimlik, List<Vector3> yolNoktalari, RutinDurakNoktasi araDurak, bool kutuphaneyeGir, Transform kutuphaneKapi)
    {
        Kimlik = kimlik;
        hedeflenenDurak = araDurak;
        kutuphaneyeGirecekMi = kutuphaneyeGir;
        kutuphaneKapiNoktasi = kutuphaneKapi;

        if (bodyRenderer != null && kimlik != null && kimlik.tisortSprite != null)
            bodyRenderer.sprite = kimlik.tisortSprite;

        rotaKuyrugu.Clear();
        if (yolNoktalari != null)
        {
            for (int i = 0; i < yolNoktalari.Count; i++)
                rotaKuyrugu.Enqueue(yolNoktalari[i]);
        }

        SiradakiHedefeGit();
    }

    private void Update()
    {
        if (durum == Durum.Bitti) return;

        if (GameManager.Instance != null && GameManager.Instance.CurrentPhase != GamePhase.Day)
        {
            Tamamla();
            return;
        }

        if (sohbetDuraklatildi)
        {
            sohbetSayaci -= Time.deltaTime;
            if (sohbetBitti && sohbetSayaci <= 0f)
            {
                sohbetDuraklatildi = false;
                if (agent != null && agent.isActiveAndEnabled)
                {
                    agent.isStopped = false;
                    agent.SetDestination(aktifHedef);
                }
            }
            return;
        }

        if (durum == Durum.DuraktaBekliyor)
        {
            beklemeSayaci -= Time.deltaTime;
            if (beklemeSayaci <= 0f)
            {
                durum = Durum.Yuruyor;
                SiradakiHedefeGit();
            }
            return;
        }

        if (agent == null || !agent.isActiveAndEnabled || agent.pathPending) return;

        if (bodyRenderer != null && Mathf.Abs(agent.velocity.x) > 0.05f)
            bodyRenderer.flipX = agent.velocity.x < 0f;

        if (agent.pathStatus != NavMeshPathStatus.PathInvalid &&
            agent.remainingDistance <= agent.stoppingDistance + 0.2f)
        {
            if (kutuphaneyeGirecekMi && kutuphaneKapiNoktasi != null &&
                Vector2.Distance(transform.position, kutuphaneKapiNoktasi.position) <= 1.5f)
            {
                kutuphaneyeGirecekMi = false;
                if (CaddeNpcYoneticisi.Instance != null)
                    CaddeNpcYoneticisi.Instance.NpcKutuphaneyeGirdi(Kimlik);
                Tamamla();
                return;
            }

            if (hedeflenenDurak != null &&
                Vector2.Distance(transform.position, hedeflenenDurak.transform.position) <= 1.5f)
            {
                durum = Durum.DuraktaBekliyor;
                beklemeSayaci = hedeflenenDurak.RastgeleBeklemeSuresi();
                hedeflenenDurak = null;
                return;
            }

            SiradakiHedefeGit();
        }
    }

    private void SiradakiHedefeGit()
    {
        if (rotaKuyrugu.Count == 0)
        {
            Tamamla();
            return;
        }

        aktifHedef = rotaKuyrugu.Dequeue();
        if (agent != null && agent.isActiveAndEnabled)
        {
            if (!agent.isOnNavMesh && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                agent.Warp(hit.position);
            agent.isStopped = false;
            agent.SetDestination(aktifHedef);
        }
    }

    private void Tamamla()
    {
        if (durum == Durum.Bitti) return;
        durum = Durum.Bitti;
        OnCaddeTamamlandi?.Invoke(this);
        Destroy(gameObject);
    }

    public void SohbetIcinDuraklat(float minimumSure = 2f)
    {
        sohbetDuraklatildi = true;
        sohbetBitti = false;
        sohbetSayaci = Mathf.Max(sohbetSayaci, minimumSure);
        if (agent != null && agent.isActiveAndEnabled) agent.isStopped = true;
    }

    public void SohbetiBitir()
    {
        if (!sohbetDuraklatildi) return;
        sohbetBitti = true;
    }

    public void SohbetEt()
    {
        if (Kimlik == null || SamimiyetVeBilgiYoneticisi.Instance == null) return;
        GunlukKonusmaSonucu sonuc = SamimiyetVeBilgiYoneticisi.Instance.KonusmaBaslat(Kimlik.musteriIsmi);
        if (sonuc == null || DialogueBox.Instance == null) return;

        List<DialogueLine> satirlar = new List<DialogueLine>();
        if (sonuc.tip == KonusmaSonucTipi.SiraliOlay && sonuc.siraliOlay != null && sonuc.siraliOlay.satirlar != null)
        {
            for (int i = 0; i < sonuc.siraliOlay.satirlar.Count; i++)
                satirlar.Add(new DialogueLine
                {
                    speakerName = Kimlik.musteriIsmi,
                    text = sonuc.siraliOlay.satirlar[i],
                    konusanCinsiyeti = Kimlik.cinsiyet,
                    konusanYasGrubu = Kimlik.GetYasGrubu()
                });
        }
        else if (!string.IsNullOrWhiteSpace(sonuc.tekSatirMetin))
        {
            satirlar.Add(new DialogueLine
            {
                speakerName = Kimlik.musteriIsmi,
                text = sonuc.tekSatirMetin,
                konusanCinsiyeti = Kimlik.cinsiyet,
                konusanYasGrubu = Kimlik.GetYasGrubu()
            });
        }

        if (satirlar.Count > 0) DialogueBox.Instance.Show(satirlar);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.RegisterChatTarget(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (other.CompareTag("Player") && PlayerInteraction.Instance != null)
            PlayerInteraction.Instance.UnregisterChatTarget(this);
    }
}

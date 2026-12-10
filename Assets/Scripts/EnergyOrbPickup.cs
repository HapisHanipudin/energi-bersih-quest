using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnergyOrbPickup : MonoBehaviour
{
    [Header("Bonus EcoCoin Eksplorasi")]
    public int coinValue = 25;
    public float spinSpeed = 90f;
    public float bobAmplitude = 0.2f;
    public float bobFrequency = 2f;
    public AudioClip pickupClip;

    private Vector3 startPos;

    public void MoveTo(Vector3 newPos)
    {
        startPos = newPos;
        transform.position = newPos;
    }

    void Start()
    {
        if (startPos == Vector3.zero)
            startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);
        float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.position = startPos + new Vector3(0f, offsetY, 0f);
    }

    private bool collected;

    private void OnTriggerEnter(Collider other)
    {
        if (collected || !other.CompareTag("Player")) return;
        collected = true;
        if (TycoonManager.Instance != null)
        {
            TycoonManager.Instance.AddCoins(coinValue);
            TycoonManager.Instance.PlaySfx(pickupClip);
        }
        PlayerProgressionManager.Instance?.AddXP(10, "Bola energi");
        GameProgressManager.Instance?.RecordOrbCollected();
        Destroy(gameObject);
    }
}

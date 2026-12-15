using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class FollowCursor : MonoBehaviour
{
   [SerializeField] private Camera cam;
   [SerializeField] private TrialManager trialManager;
   [SerializeField] private float noiseFrequency = 2f;

   private float halfHeight, halfWidth, radius;
   private Queue<(float time, Vector3 position)> positionHistory = new Queue<(float, Vector3)>();
   private float noiseOffsetX, noiseOffsetY;
   private bool wasTrialActive = false;
   
   public Vector3 ActualInputPosition { get; private set; }
   
   private void Awake()
   {
       if (cam == null)
       {
           cam = Camera.main;
       }

       halfHeight = cam.orthographicSize;
       halfWidth = halfHeight * cam.aspect;
       radius = transform.localScale.x * 0.5f;

   }
   
   void Update()
   {
       if (trialManager == null || !trialManager.isTrialActive ||Mouse.current == null)
       {
           if (wasTrialActive)
           {
               positionHistory.Clear();
               wasTrialActive = false;
           }

           return;
       }

       if (!wasTrialActive)
       {
           wasTrialActive = true;
           positionHistory.Clear();
           noiseOffsetX = Random.Range(0, 9999f);
           noiseOffsetY = Random.Range(0, 9999f);

       }
       
       Vector3 cursorPosition = Mouse.current.position.ReadValue(); 
       Vector3 worldPosition = cam.ScreenToWorldPoint(cursorPosition);
       worldPosition.z = transform.position.z;
       ActualInputPosition = worldPosition;
       
       float lagSeconds = trialManager.CurrentCondition != null ? trialManager.CurrentCondition.lagSeconds : 0f;
       positionHistory.Enqueue((Time.time,worldPosition));

       while (positionHistory.Count > 1 && (Time.time - positionHistory.Peek().time) > lagSeconds)
       {
           positionHistory.Dequeue();
       }

       Vector3 finalPosition = positionHistory.Peek().position;
       
       float noiseAmplitude = trialManager.CurrentCondition != null ? trialManager.CurrentCondition.noiseAmplitude : 0f;
       if (noiseAmplitude > 0f)
       {
           float t = Time.time * noiseFrequency;
           float jx = (Mathf.PerlinNoise(t + noiseOffsetX, 0.5f) - 0.5f) * 2f * noiseAmplitude;
           float jy = (Mathf.PerlinNoise(t + noiseOffsetY, 0.5f) - 0.5f) * 2f * noiseAmplitude;
           finalPosition.x  += jx;
           finalPosition.y += jy;
       }
       
       Vector3 camPos = cam.transform.position;
       worldPosition.x = Mathf.Clamp(finalPosition.x, camPos.x - halfWidth + radius, camPos.x + halfWidth - radius);
       worldPosition.y = Mathf.Clamp(finalPosition.y, camPos.y - halfHeight + radius, camPos.y + halfHeight - radius);
       
       transform.position = finalPosition;
       
   }
}

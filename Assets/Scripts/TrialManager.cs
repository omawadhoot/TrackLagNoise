using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using Newtonsoft.Json;
using TMPro;

    [System.Serializable]
    public class NoiseSetting
    {
        public string name;
        public float amplitude;
    }

    [System.Serializable]
    public class ExperimentConfig
    {
        public int trialsPerCondition;
        public List<float> lag;
        public List<NoiseSetting> noise;
    }

    [System.Serializable]
    public class TrialCondition
    {
        public float lagSeconds;
        public float lagMs;
        public string noiseName;
        public float noiseAmplitude;
    }

    public class TrialManager : MonoBehaviour
    {
        [SerializeField] private Button restartButton;
        [SerializeField] private TextMeshProUGUI trialStateText;
        [SerializeField] private TextMeshProUGUI trialNumberText;
        [SerializeField] private string configFileName = "config.json";
        [SerializeField] private MoveTheTarget movingTarget;
        [SerializeField] private FollowCursor inputCursor;
        [SerializeField] private GameObject ratingPanel;

        
        public bool isTrialActive { get; private set; } = false;
        public int trialNumber { get; private set; } = 0;
        public TrialCondition CurrentCondition { get; private set; }

        private float trialDuration = 10f;
        private float timeRemaining;
        private List <TrialCondition> trialConditions = new List<TrialCondition>();
        private List<int> shuffledIndices = new List<int>();

        private string frameLevelCsvPath;
        private string trialLevelCsvPath;
        private List<string> frameLines = new List<string>();
        private double trialErrorSum = 0.0;
        private int trialFrameCount = 0;

        void Start()
        {
            if(ratingPanel != null) ratingPanel.SetActive(false);
            loadAndShuffle();
            trialStateText.text = "Start Trial";
            trialNumberText.text = "0";
            restartButton.onClick.AddListener(StartTrial);

            string logDir = Path.Combine(Application.dataPath, "../Logs");
            Directory.CreateDirectory(logDir); 
            
            string sessionStamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string participantDir = Path.Combine(Application.dataPath, "../Logs", $"Participant_{sessionStamp}");
            Directory.CreateDirectory(participantDir); 
            
            frameLevelCsvPath = Path.Combine(participantDir, $"Frame_Level_{sessionStamp}.csv");
            trialLevelCsvPath = Path.Combine(participantDir, $"Trial_Level_{sessionStamp}.csv");
            
            File.WriteAllText(frameLevelCsvPath, "timestamp,trial_number,lag,noise_level,actual_input_x,actual_input_y,displayed_cursor_x,displayed_cursor_y,target_x,target_y\n");
            File.WriteAllText(trialLevelCsvPath,"trial_number,lag,noise_level,mean_tracking_error,rating\n");
        }

        void loadAndShuffle()
        {
            string filePath = Path.Combine(Application.streamingAssetsPath, configFileName);
            if (!File.Exists(filePath))
            {
                Debug.LogError($"Missing config file at {filePath}");
                return;
            }
            
            string json = File.ReadAllText(filePath);
            ExperimentConfig config = JsonConvert.DeserializeObject<ExperimentConfig>(json);
            
            trialConditions.Clear();
            shuffledIndices.Clear();
            
            int index = 0;
            for (int rep = 0; rep < config.trialsPerCondition; rep++)
            {
                foreach (float lagVal in config.lag)
                {
                    foreach (NoiseSetting noise in config.noise)
                    {
                        trialConditions.Add(new TrialCondition
                        {
                            lagMs = lagVal,
                            lagSeconds = lagVal / 1000f,
                            noiseName = noise.name,
                            noiseAmplitude = noise.amplitude
                        });
                        shuffledIndices.Add(index++);
                    }
                }
            }
            ShuffleList(shuffledIndices);
        }

        public List<int> ShuffleList(List<int> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i+1);
                int temp = list[i];
                list[i] = list[j];
                list[j] = temp;
            }

            return list;
        }
        
        public void StartTrial()
        {
            if (isTrialActive) return;

            if (trialNumber >= shuffledIndices.Count)
            {
                trialStateText.text = "Experiment Complete";
                return;
            }
            
            isTrialActive = true;
            movingTarget.trialDuration = trialDuration;
            movingTarget.StartNewTrial();

            frameLines.Clear();
            trialErrorSum = 0.0;
            trialFrameCount = 0;
            
            timeRemaining = trialDuration;
            trialNumber++;
            trialNumberText.text = trialNumber.ToString();
            
            CurrentCondition = trialConditions[shuffledIndices[trialNumber - 1]];
        }

        void Update()
        {
            if (!isTrialActive && ratingPanel != null && ratingPanel.activeSelf && Keyboard.current != null)
            {
                if (Keyboard.current.digit1Key.wasPressedThisFrame || Keyboard.current.numpad1Key.wasPressedThisFrame) SubmitRating(1);
                else if (Keyboard.current.digit2Key.wasPressedThisFrame || Keyboard.current.numpad2Key.wasPressedThisFrame) SubmitRating(2);
                else if (Keyboard.current.digit3Key.wasPressedThisFrame || Keyboard.current.numpad3Key.wasPressedThisFrame) SubmitRating(3);
                else if (Keyboard.current.digit4Key.wasPressedThisFrame || Keyboard.current.numpad4Key.wasPressedThisFrame) SubmitRating(4);
                else if (Keyboard.current.digit5Key.wasPressedThisFrame || Keyboard.current.numpad5Key.wasPressedThisFrame) SubmitRating(5);
                else if (Keyboard.current.digit6Key.wasPressedThisFrame || Keyboard.current.numpad6Key.wasPressedThisFrame) SubmitRating(6);
                else if (Keyboard.current.digit7Key.wasPressedThisFrame || Keyboard.current.numpad7Key.wasPressedThisFrame) SubmitRating(7);
                return;
            }
            
            if (!isTrialActive) return;
            
            timeRemaining -= Time.deltaTime;
            if (timeRemaining > 0f)
            {
                trialStateText.text = Mathf.CeilToInt(timeRemaining).ToString();
            }
            else
            {
                timeRemaining = 0f;
                isTrialActive = false;
                trialStateText.text = "Restart Trial";

                if (movingTarget != null)
                {
                    movingTarget.StopTrial();
                }

                restartButton.interactable = false;
                trialStateText.text = "Select Rating (1-7)";
                if (ratingPanel != null) ratingPanel.SetActive(true);

            }
        }

        public void SubmitRating(int rating)
        {
            SaveTrialCsvs(rating);
            
            if(ratingPanel != null) ratingPanel.SetActive(false);
            restartButton.interactable = true;

            if (trialNumber >= shuffledIndices.Count)
            {
                trialStateText.text = "Experiment Complete";
                restartButton.interactable = false;
            }
            else
            {
                trialStateText.text = "Next Trial";
            }
        }

        private void LateUpdate()
        {
            if (!isTrialActive || inputCursor == null || movingTarget == null || CurrentCondition == null) return;

            double timestamp = Time.realtimeSinceStartupAsDouble;
            Vector3 actualPosition = inputCursor.ActualInputPosition;
            Vector3 displayedPosition = inputCursor.transform.position;
            Vector3 targetPosition = movingTarget.TargetPosition;
            
            float frameError = Vector2.Distance(displayedPosition, targetPosition);
            trialErrorSum += frameError;
            trialFrameCount++;
            
            frameLines.Add($"{timestamp:F6},{trialNumber},{CurrentCondition.lagMs},{CurrentCondition.noiseAmplitude},{actualPosition.x:F4},{actualPosition.y:F4},{displayedPosition.x:F4},{displayedPosition.y:F4},{targetPosition.x:F4},{targetPosition.y:F4}");
        }

        private void SaveTrialCsvs(int rating)
        {
            File.AppendAllLines(frameLevelCsvPath, frameLines);
            frameLines.Clear();

            double meanError = trialFrameCount > 0 ? (trialErrorSum / trialFrameCount) : 0f;
            File.AppendAllText(trialLevelCsvPath, $"{trialNumber},{CurrentCondition.lagMs},{CurrentCondition.noiseAmplitude},{meanError:F4},{rating}\n");

            Debug.Log($"Saved Trial {trialNumber} CSVs to: {Path.GetFullPath(Path.GetDirectoryName(trialLevelCsvPath))}");
        }
        
        private void OnDestroy() { restartButton.onClick.RemoveListener(StartTrial); }
    }
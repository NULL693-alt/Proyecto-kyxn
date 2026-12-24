using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace FrecuenciaKynx.Core
{
    [Serializable]
    public class MissionObjective
    {
        [Tooltip("Identificador único (ej: 'tarjeta_acceso', 'grabacion_1', 'generador_1').")]
        public string id;

        [Tooltip("Texto que verá el jugador en pantalla.")]
        public string description;

        [Tooltip("Se marca automáticamente al completarse.")]
        public bool isCompleted;
    }

    /// <summary>
    /// Lleva el registro de objetivos de la misión actual y avisa al GameManager cuando todos se completan.
    /// </summary>
    public class ObjectiveManager : MonoBehaviour
    {
        public static ObjectiveManager Instance { get; private set; }

        [Header("Lista de objetivos de esta misión")]
        [SerializeField] private List<MissionObjective> objectives = new List<MissionObjective>();

        [Tooltip("Si está activo, al completar todos los objetivos se muestra automáticamente la pantalla de Misión Completada.")]
        [SerializeField] private bool autoCompleteMission = true;

        public event Action<string> OnObjectivesUpdated;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            NotifyUI();
        }

        public void CompleteObjective(string objectiveId)
        {
            if (string.IsNullOrEmpty(objectiveId)) return;

            bool changed = false;
            foreach (MissionObjective obj in objectives)
            {
                if (obj.id == objectiveId && !obj.isCompleted)
                {
                    obj.isCompleted = true;
                    changed = true;
                    break;
                }
            }

            if (changed)
            {
                NotifyUI();
                CheckAllCompleted();
            }
        }

        public bool IsObjectiveCompleted(string objectiveId)
        {
            foreach (MissionObjective obj in objectives)
            {
                if (obj.id == objectiveId)
                    return obj.isCompleted;
            }
            return false;
        }

        public string GetFormattedObjectivesText()
        {
            StringBuilder sb = new StringBuilder();
            foreach (MissionObjective obj in objectives)
            {
                string mark = obj.isCompleted ? "[X] " : "[ ] ";
                sb.AppendLine(mark + obj.description);
            }
            return sb.ToString();
        }

        private void NotifyUI()
        {
            OnObjectivesUpdated?.Invoke(GetFormattedObjectivesText());
        }

        private void CheckAllCompleted()
        {
            if (!autoCompleteMission || objectives.Count == 0) return;

            foreach (MissionObjective obj in objectives)
            {
                if (!obj.isCompleted)
                    return;
            }

            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerMissionComplete();
            }
        }
    }
}

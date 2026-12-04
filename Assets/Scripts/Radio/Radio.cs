using UnityEngine;
using FMODUnity;
using FMOD.Studio;

public class Radio : MonoBehaviour
{
    [Header("FMOD Events")]
    [SerializeField] private EventReference musicEvent;
    [SerializeField] private EventReference interactionEvent;

    [Header("Music Settings")]
    [SerializeField] private string parameterName = "Intensidade";

    [SerializeField] private bool useLabeledParameter = false;

    [SerializeField, Range(1, 3)]
    private int initialIntensity = 1;

    [Header("Runtime")]
    [SerializeField] private int currentIntensity;

    [SerializeField] private PLAYBACK_STATE playbackState;

    [Header("Debug")]
    [SerializeField] private bool debugMode = false;

    private EventInstance musicInstance;
    private bool hasStarted;

    private void Start()
    {
        hasStarted = true;
        StartMusic();
    }

    private void OnEnable()
    {
        if (hasStarted)
        {
            StartMusic();
        }
    }

    private void OnDisable()
    {
        StopMusic();
    }

    private void Update()
    {
        if (musicInstance.isValid())
        {
            musicInstance.getPlaybackState(out playbackState);
        }
    }

    private void StartMusic()
    {
        if (musicEvent.IsNull)
        {
            Debug.LogError(
                "[Radio] Evento de música não configurado.",
                this
            );

            return;
        }

        if (musicInstance.isValid())
            return;

        currentIntensity = initialIntensity;

        try
        {
            musicInstance =
                RuntimeManager.CreateInstance(musicEvent);
        }
        catch (System.Exception exception)
        {
            Debug.LogError(
                $"[Radio] Erro ao criar instância: " +
                $"{exception.Message}",
                this
            );

            return;
        }

        if (!musicInstance.isValid())
        {
            Debug.LogError(
                "[Radio] Instância FMOD inválida.",
                this
            );

            return;
        }

        if (debugMode)
        {
            Debug.Log(
                "[Radio] Instância criada com sucesso.",
                this
            );

            LogAvailableParameters();
        }

        FMOD.RESULT positionResult =
            musicInstance.set3DAttributes(
                RuntimeUtils.To3DAttributes(transform.position)
            );

        if (positionResult != FMOD.RESULT.OK)
        {
            Debug.LogError(
                $"[Radio] Erro ao definir posição: {positionResult}",
                this
            );

            StopMusic();
            return;
        }

        if (!SetIntensity(initialIntensity))
        {
            StopMusic();
            return;
        }

        FMOD.RESULT result = musicInstance.start();

        if (result != FMOD.RESULT.OK)
        {
            Debug.LogError(
                $"[Radio] Erro ao iniciar música: {result}",
                this
            );

            StopMusic();
            return;
        }

        if (debugMode)
        {
            Debug.Log(
                $"[Radio] Música iniciada. " +
                $"Intensidade: {currentIntensity}",
                this
            );
        }
    }

    public void ChangeMusic()
    {
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning(
                "[Radio] Componente desativado.",
                this
            );

            return;
        }

        if (!musicInstance.isValid())
        {
            Debug.LogWarning(
                "[Radio] Não foi possível trocar a música. " +
                "A instância FMOD está inválida.",
                this
            );

            return;
        }

        int nextIntensity = currentIntensity >= 3 ? 1 : currentIntensity + 1;

        if (!SetIntensity(nextIntensity))
            return;

        if (!interactionEvent.IsNull)
        {
            RuntimeManager.PlayOneShot(
                interactionEvent,
                transform.position
            );

            Debug.Log("SOM UI TOCOU !");
        }
        else
        {
            Debug.LogWarning(
                "[Radio] Evento UISom não configurado.",
                this
            );
        }

        if (debugMode)
        {
            Debug.Log(
                $"[Radio] Música alterada para: {currentIntensity}",
                this
            );
        }
    }

    private bool SetIntensity(int intensity)
    {
        FMOD.RESULT result;

        if (useLabeledParameter)
        {
            result = musicInstance.setParameterByNameWithLabel(
                parameterName,
                intensity.ToString(),
                true
            );
        }
        else
        {
            result = musicInstance.setParameterByName(
                parameterName,
                intensity,
                true
            );
        }

        if (result != FMOD.RESULT.OK)
        {
            Debug.LogError(
                $"[Radio] Falha ao definir parâmetro " +
                $"'{parameterName}' para '{intensity}'. " +
                $"Resultado: {result}",
                this
            );

            return false;
        }

        currentIntensity = intensity;

        if (debugMode)
        {
            FMOD.RESULT readResult =
                musicInstance.getParameterByName(
                    parameterName,
                    out float value,
                    out float finalValue
                );

            if (readResult == FMOD.RESULT.OK)
            {
                Debug.Log(
                    $"[Radio] Intensidade solicitada: {intensity} | " +
                    $"Valor FMOD: {value} | " +
                    $"Valor final: {finalValue}",
                    this
                );
            }
        }

        return true;
    }

    private void LogAvailableParameters()
    {
        if (musicInstance.getDescription(
            out EventDescription description) != FMOD.RESULT.OK)
        {
            return;
        }

        if (description.getParameterDescriptionCount(
            out int count) != FMOD.RESULT.OK)
        {
            return;
        }

        Debug.Log(
            $"[Radio] Quantidade de parâmetros: {count}",
            this
        );

        for (int i = 0; i < count; i++)
        {
            FMOD.RESULT result = description.getParameterDescriptionByIndex(
                    i,
                    out PARAMETER_DESCRIPTION parameter
                );

            if (result != FMOD.RESULT.OK)
                continue;

            Debug.Log(
                $"[Radio] Parâmetro encontrado: {parameter.name} | " +
                $"Min: {parameter.minimum} | " +
                $"Max: {parameter.maximum} | " +
                $"Default: {parameter.defaultvalue} | " +
                $"Flags: {parameter.flags}",
                this
            );
        }
    }

    private void StopMusic()
    {
        if (!musicInstance.isValid())
            return;

        musicInstance.stop(
            FMOD.Studio.STOP_MODE.IMMEDIATE
        );

        musicInstance.release();

        musicInstance = default;

        playbackState = PLAYBACK_STATE.STOPPED;
    }
}
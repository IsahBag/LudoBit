using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using System.Collections;
using UnityEngine.UI;

public class LoginManager : MonoBehaviour
{
    [Header("Configurações")]
    [SerializeField] private string apiUrl = "http://seu-servidor.com/api/login";
    [SerializeField] private string sceneToLoad = "HomePage";

    [Header("Referências UI")]
    [SerializeField] private InputField emailInput;
    [SerializeField] private InputField passwordInput;
    [SerializeField] private Text errorText;

    public void AttemptLogin()
    {
        string email = emailInput.text.Trim();
        string password = passwordInput.text.Trim();

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            errorText.text = "Preencha todos os campos";
            return;
        }

        StartCoroutine(LoginCoroutine(email, password));
    }

    private IEnumerator LoginCoroutine(string email, string password)
    {
        errorText.gameObject.SetActive(false);

        // 1. Criar o objeto JSON CORRETAMENTE
        LoginRequestData requestData = new LoginRequestData
        {
            email = email,
            senha = password
        };

        string jsonData = JsonUtility.ToJson(requestData);
        byte[] postData = System.Text.Encoding.UTF8.GetBytes(jsonData);

        Debug.Log("JSON sendo enviado: " + jsonData);

        using (UnityWebRequest request = new UnityWebRequest(apiUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(postData);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Debug.Log("Resposta completa: " + request.downloadHandler.text);
                
                // Verifica se o JSON é válido antes de carregar
                if (!string.IsNullOrEmpty(request.downloadHandler.text) && 
                    request.downloadHandler.text != "{}")
                {
                    PlayerData.Instance.LoadData(request.downloadHandler.text);
                    
                    // Verificação adicional
                    if (PlayerData.Instance.ID_Jogador > 0)
                    {
                        SceneManager.LoadScene(sceneToLoad);
                    }
                    else
                    {
                        errorText.text = "Falha ao carregar dados do jogador";
                        errorText.gameObject.SetActive(true);
                    }
                }
                else
                {
                    errorText.text = "Resposta inválida do servidor";
                    errorText.gameObject.SetActive(true);
                }
            }
        }
    }

    private void HandleError(UnityWebRequest request)
    {
        string errorMessage = request.responseCode switch
        {
            400 => "Dados inválidos",
            401 => "Credenciais incorretas",
            415 => "Formato de dados não suportado",
            _ => $"Erro: {request.error}"
        };
        ShowError(errorMessage);
    }

    private void ShowError(string message)
    {
        errorText.text = message;
        errorText.gameObject.SetActive(true);
    }

    [System.Serializable]
    private class LoginRequestData
    {
        public string email;
        public string senha;
    }
}
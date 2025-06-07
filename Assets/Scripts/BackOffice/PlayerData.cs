using UnityEngine;
using System;

[System.Serializable]
public class PlayerData : MonoBehaviour
{
    public static PlayerData Instance { get; private set; }

    // Campos exatamente como retornados pelo JSON (case-sensitive)
    public int ID_Jogador;
    public string NomeUsuario;
    public string Email;
    public string Tipo_User;
    public string DataCadastro;
    public string ImagemUsuario;
    public int Moedas;
    public int Gemas;
    public int PartidasJogadas;
    public int Vitorias;
    public string UltimoLogin;
    public int ID_Peao_Equipado;
    public int ID_Tabuleiro_Equipado;
    public int ID_Dado_Equipado;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadData(string jsonResponse)
    {
        try
        {
            // Verificação de segurança
            if (string.IsNullOrEmpty(jsonResponse) || jsonResponse == "{}")
            {
                Debug.LogError("JSON vazio ou inválido");
                return;
            }

            Debug.Log("JSON recebido: " + jsonResponse);

            // Desserialização alternativa para campos com nomes complexos
            JsonUtility.FromJsonOverwrite(jsonResponse, this);

            // Verificação dos dados
            if (ID_Jogador <= 0)
            {
                Debug.LogError("Dados não foram carregados corretamente");
                return;
            }

            Debug.Log($"Dados carregados - ID: {ID_Jogador}, Nome: {NomeUsuario}, Moedas: {Moedas}");
        }
        catch (Exception e)
        {
            Debug.LogError("Erro ao carregar dados: " + e.Message);
        }
    }

    // Propriedade para acessar a data formatada
    public DateTime DataCadastroDateTime
    {
        get
        {
            if (DateTime.TryParse(DataCadastro, out DateTime result))
                return result;
            return DateTime.MinValue;
        }
    }
}
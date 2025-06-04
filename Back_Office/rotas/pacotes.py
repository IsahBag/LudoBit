from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

pacotes_bp = Blueprint('pacotes', __name__)

# ----------- ROTAS PARA LISTAGEM ----------- #

# Rotas para listar Pacotes
@pacotes_bp.route('/listar_pacotes')
#@admin_required
def listar_pacotes():
    categoria = request.args.get('categoria')
    conn = get_connection()
    cursor = conn.cursor(as_dict=True)

    if categoria:
        consulta = """
            SELECT DISTINCT p.* FROM Pacote p
            LEFT JOIN Peao pe ON p.ID_Pacote = pe.ID_Pacote AND %s = 'Peao'
            LEFT JOIN Tabuleiro t ON p.ID_Pacote = t.ID_Pacote AND %s = 'Tabuleiro'
            LEFT JOIN Dado d ON p.ID_Pacote = d.ID_Pacote AND %s = 'Dado'
            WHERE (%s = 'Peao' AND pe.ID_Peao IS NOT NULL)
               OR (%s = 'Tabuleiro' AND t.ID_Tabuleiro IS NOT NULL)
               OR (%s = 'Dado' AND d.ID_Dado IS NOT NULL)
        """
        cursor.execute(consulta, (categoria, categoria, categoria, categoria, categoria, categoria))
    else:
        cursor.execute("SELECT * FROM Pacote")

    pacotes = cursor.fetchall()
    cursor.close()
    conn.close()
    
    return render_template('listar_pacotes.html', pacotes=pacotes, categoria_selecionada=categoria)

# Rota para listar Peões
@pacotes_bp.route('/pacotes/peoes')
#@admin_required
def listar_peoes():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("""
        SELECT p.ID_Peao, p.Cor_Peao, p.Url_Peao, pacote.Nome AS Nome_Pacote
        FROM Peao p
        JOIN Pacote pacote ON p.ID_Pacote = pacote.ID_Pacote
    """)
    colunas = [column[0] for column in cursor.description]
    peoes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('pacotes/listar_peoes.html', peoes=peoes)

# Rota para listar Tabuleiros
@pacotes_bp.route('/pacotes/tabuleiros')
#@admin_required
def listar_tabuleiros():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("""
        SELECT t.ID_Tabuleiro, t.Url_Tabuleiro, pacote.Nome AS Nome_Pacote
        FROM Tabuleiro t
        JOIN Pacote pacote ON t.ID_Pacote = pacote.ID_Pacote
    """)
    colunas = [column[0] for column in cursor.description]
    tabuleiros = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('pacotes/listar_tabuleiros.html', tabuleiros=tabuleiros)

# Rota para listar Dados
@pacotes_bp.route('/pacotes/dados')
#@admin_required
def listar_dados():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("""
        SELECT d.ID_Dado, d.Url_Face_1, d.Url_Face_2, d.Url_Face_3, d.Url_Face_4, d.Url_Face_5, d.Url_Face_6, pacote.Nome AS Nome_Pacote
        FROM Dado d
        JOIN Pacote pacote ON d.ID_Pacote = pacote.ID_Pacote
    """)
    colunas = [column[0] for column in cursor.description]
    dados = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('pacotes/listar_dados.html', dados=dados)


# ----------- ROTAS PARA CRIAÇÃO ----------- #














@pacotes_bp.route('/novo_tema', methods=['GET', 'POST'])
#@admin_required
def novo_tema():
    if request.method == 'POST':
        dados = request.form
        arquivos = request.files
        # Upload de cada imagem
        url_tabuleiro = upload_para_imgur(arquivos.get('tabuleiro'))
        url_peca_vermelha = upload_para_imgur(arquivos.get('peca_vermelha'))
        url_peca_azul = upload_para_imgur(arquivos.get('peca_azul'))
        url_peca_verde = upload_para_imgur(arquivos.get('peca_verde'))
        url_peca_amarela = upload_para_imgur(arquivos.get('peca_amarela'))
        url_dado_1 = upload_para_imgur(arquivos.get('dado_1'))
        url_dado_2 = upload_para_imgur(arquivos.get('dado_2'))
        url_dado_3 = upload_para_imgur(arquivos.get('dado_3'))
        url_dado_4 = upload_para_imgur(arquivos.get('dado_4'))
        url_dado_5 = upload_para_imgur(arquivos.get('dado_5'))
        url_dado_6 = upload_para_imgur(arquivos.get('dado_6'))
        # Aqui você pode:
        # 1. Guardar todos os links num dicionário ou JSON
        # 2. Inserir no banco como um campo 'Imagem' (coluna atual) ou criar novas colunas
        imagens_json = {
            "tabuleiro": url_tabuleiro,
            "pecas": {
                "vermelha": url_peca_vermelha,
                "azul": url_peca_azul,
                "verde": url_peca_verde,
                "amarela": url_peca_amarela
            },
            "dados": {
                "1": url_dado_1,
                "2": url_dado_2,
                "3": url_dado_3,
                "4": url_dado_4,
                "5": url_dado_5,
                "6": url_dado_6
            }
        }

        import json
        imagens_serializadas = json.dumps(imagens_json)  # armazenar como string no campo 'Imagem'

        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO Itens (Nome, Descricao, Imagem, EhGratis, ValorMoedas, ValorGemas)
            VALUES (%s, %s, %s, %s, %s, %s)
        """, (
            dados['Nome'],
            dados['Descricao'],
            imagens_serializadas,
            int(dados.get('EhGratis', 0)),
            int(dados.get('ValorMoedas', 0)),
            int(dados.get('ValorGemas', 0))
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_temas.html', itens=itens, mensagem="Tema criado com sucesso!", tipo="success")
    return render_template('novo_tema.html')

# Rota para editar tema
@pacotes_bp.route('/editar_tema/<int:id>', methods=['GET', 'POST'])
#@admin_required
def editar_tema(id):
    conn   = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados    = request.form
        arquivos = request.files
        # --- 1. Carrega o JSON com as URLs já existentes (vem num campo hidden) ---
        imagens_json = json.loads(dados.get('imagens_existentes', '{}'))
        # --- 2. Atualiza o JSON somente se o usuário escolher um novo arquivo ---
        campos = [
            'tabuleiro', 'peca_vermelha', 'peca_azul', 'peca_verde', 'peca_amarela',
            'dado_1', 'dado_2', 'dado_3', 'dado_4', 'dado_5', 'dado_6'
        ]
        for campo in campos:
            arquivo = arquivos.get(campo)
            if arquivo and arquivo.filename:                 # usuário enviou novo arquivo
                url = upload_para_imgur(arquivo)
                if url:                                      # só atualiza se o upload deu certo
                    if campo.startswith('peca_'):
                        cor = campo.split('_')[1]            # vermelho/azul/…
                        imagens_json.setdefault('pecas', {})[cor] = url
                    elif campo.startswith('dado_'):
                        face = campo.split('_')[1]           # 1…6
                        imagens_json.setdefault('dados', {})[face] = url
                    else:                                    # tabuleiro
                        imagens_json['tabuleiro'] = url

        imagens_serializadas = json.dumps(imagens_json)
        # --- 3. Atualiza o restante dos campos ---
        cursor.execute("""
            UPDATE Itens SET
                Nome         = %s,
                Descricao    = %s,
                Imagem       = %s,
                EhGratis     = %s,
                ValorMoedas  = %s,
                ValorGemas = %s
            WHERE ID_Item = %s
        """, (
            dados['Nome'],
            dados['Descricao'],
            imagens_serializadas,
            int(dados.get('EhGratis', 0)),
            int(dados.get('ValorMoedas', 0)),
            int(dados.get('ValorGemas', 0)),
            id
        ))
        conn.commit()
        # Lista atualizada
        cursor.execute("SELECT * FROM Itens")
        colunas = [c[0] for c in cursor.description]
        itens   = [dict(zip(colunas, r)) for r in cursor.fetchall()]
        conn.close()
        return render_template(
            'listar_temas.html',
            itens=itens,
            mensagem="Tema atualizado com sucesso!",
            tipo="success"
        )
    # ----- GET: carrega dados para o formulário -----
    cursor.execute("SELECT * FROM Itens WHERE ID_Item = %s", (id,))
    colunas = [c[0] for c in cursor.description]
    item    = dict(zip(colunas, cursor.fetchone()))
    conn.close()
    # Converte o JSON de imagens para dicionário (ou {} se vazio)
    imagens = json.loads(item.get('Imagem') or '{}')
    return render_template('editar_tema.html', item=item, imagens=imagens)


# ----------- ROTAS PARA EXCLUSÃO ----------- #
    
# Rota para excluir tema
@pacotes_bp.route('/deletar_tema/<int:id>', methods=['POST'])
#@admin_required
def deletar_tema(id):
    conn = get_connection()
    cursor = conn.cursor()

    # Verificar se o item está relacionado com alguma compra
    cursor.execute("SELECT COUNT(*) FROM Compra WHERE ID_Item = %s", (id,))
    compras_relacionadas = cursor.fetchone()[0]

    # Verificar se o item está relacionado com algum jogador (por exemplo como skin)
    cursor.execute("SELECT COUNT(*) FROM Jogadores WHERE ID_Skin = %s", (id,))
    jogadores_relacionados = cursor.fetchone()[0]

    if compras_relacionadas > 0 or jogadores_relacionados > 0:
        # Atualizar a lista de itens mesmo sem excluir
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        mensagem = "❌ Não é possível excluir este tema, pois ele está vinculado a: "
        if compras_relacionadas > 0:
            mensagem += "uma ou mais compras"
        if compras_relacionadas > 0 and jogadores_relacionados > 0:
            mensagem += " e "
        if jogadores_relacionados > 0:
            mensagem += "um ou mais jogadores"
        mensagem += "."

        return render_template(
            'listar_temas.html',
            itens=itens,
            mensagem=mensagem,
            tipo="danger"
        )

    # Buscar as imagens antes de deletar
    cursor.execute("SELECT Imagem FROM Itens WHERE ID_Item = %s", (id,))
    row = cursor.fetchone()
    if row:
        try:
            imagens = json.loads(row[0]) if row[0] else {}
            print("Imagens a serem removidas:", imagens)
            # Aqui você pode excluir os arquivos, se forem locais
        except json.JSONDecodeError:
            print("O campo 'Imagem' não está no formato JSON.")

    try:
        # Tentar deletar o item
        cursor.execute("DELETE FROM Itens WHERE ID_Item = %s", (id,))
        conn.commit()

        # Atualizar a lista após exclusão
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_temas.html',
            itens=itens,
            mensagem="Item excluído com sucesso!",
            tipo="success"
        )

    except IntegrityError:
        conn.rollback()
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_temas.html',
            itens=itens,
            mensagem="❌ Não foi possível excluir este tema devido a dependências.",
            tipo="danger"
        )

    except Exception as e:
        conn.rollback()
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_temas.html',
            itens=itens,
            mensagem=f"Erro ao tentar excluir o tema: {str(e)}",
            tipo="danger"
        )

# Confirmar exclusão do pacote
@pacotes_bp.route('/confirmar_delete_pacote/<int:id>')
#@admin_required
def confirmar_delete_pacote(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Pacote WHERE ID_Pacote = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Pacote não encontrado", 404
    colunas = [column[0] for column in cursor.description]
    item = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_pacote.html', item=item)
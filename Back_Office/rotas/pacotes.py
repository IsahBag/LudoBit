from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import requests
import json
import os
import base64

pacotes_bp = Blueprint('pacotes', __name__)

# Obter o id da categoria
def obter_id_categoria(nome_categoria):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT ID_Categoria FROM Categoria WHERE Nome_Categoria = %s", (nome_categoria,))
    id_categoria = cursor.fetchone()[0]
    conn.close()
    return id_categoria

# ----------- ROTAS PARA LISTAGEM ----------- #

# Rotas para listar Pacotes
@pacotes_bp.route('/listar_pacotes')
#@admin_required
def listar_pacotes():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Pacote")
    colunas = [column[0] for column in cursor.description]
    pacotes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_pacotes.html', pacotes=pacotes)

# Rota para detalhar pacote e mostrar todos os itens vinculados ao pacote
@pacotes_bp.route('/detalhes_pacote/<int:id>', methods=['GET', 'POST'])
def detalhes_pacote(id):
    conn = get_connection()
    cursor = conn.cursor(as_dict=True)

    # Buscar informações do pacote
    cursor.execute("SELECT * FROM Pacote WHERE ID_Pacote = %s", (id,))
    pacote = cursor.fetchone()

    # Buscar peões
    cursor.execute("SELECT * FROM Peao WHERE ID_Pacote = %s", (id,))
    peoes = cursor.fetchall()

    # Buscar tabuleiro
    cursor.execute("SELECT * FROM Tabuleiro WHERE ID_Pacote = %s", (id,))
    tabuleiro = cursor.fetchone()

    # Buscar dado
    cursor.execute("SELECT * FROM Dado WHERE ID_Pacote = %s", (id,))
    dado = cursor.fetchone()

    conn.close()
    return render_template('detalhes_pacote.html', pacote=pacote, peoes=peoes, tabuleiro=tabuleiro, dado=dado)

# ----------- ROTAS PARA CRIAÇÃO ----------- #

@pacotes_bp.route("/novo_pacote", methods=["GET", "POST"])
#@admin_required
def novo_pacote():
    if request.method == "POST":
        nome = request.form["nome"]
        descricao = request.form["descricao"]
        eh_gratis = "eh_gratis" in request.form
        valor_moedas = request.form.get("valor_moedas", type=int, default=0)
        valor_gemas = request.form.get("valor_gemas", type=int, default=0)

        url_tabuleiro = request.form.get("url_tabuleiro", "").strip()
        peoes = {
            cor: request.form.get(f"url_peao_{cor}", "").strip() for cor in ["vermelho", "verde", "amarelo", "azul"]
        }
        dados = [request.form.get(f"url_face_{i}", "").strip() for i in range(1, 7)]

        conn = get_connection()
        cursor = conn.cursor()

        try:
            # Inserir o pacote
            cursor.execute("""
                INSERT INTO Pacote (Nome, Descricao, EhGratis, ValorMoedas, ValorGemas)
                OUTPUT INSERTED.Id_Pacote
                VALUES (%s, %s, %s, %s, %s)
            """, (nome, descricao, eh_gratis, valor_moedas, valor_gemas))
            id_pacote = cursor.fetchone()[0]

            # TABULEIRO: ID_Categoria = 2
            if url_tabuleiro:
                cursor.execute("""
                    INSERT INTO Tabuleiro (Id_Pacote, URL_Tabuleiro, ID_Categoria)
                    VALUES (%s, %s, %s)
                """, (id_pacote, url_tabuleiro, 2))

            # PEAO: ID_Categoria = 1
            if any(peoes.values()):
                for cor, url in peoes.items():
                    if url:
                        cursor.execute("""
                            INSERT INTO Peao (Id_Pacote, Cor_Peao, URL_Peao, ID_Categoria)
                            VALUES (%s, %s, %s, %s)
                        """, (id_pacote, cor, url, 1))

            # DADO: ID_Categoria = 3
            # Inserir dado (com 6 faces em uma linha)
            if all(dados):  # Garante que todas as 6 URLs foram preenchidas
                cursor.execute("""
                    INSERT INTO Dado (Id_Pacote, URL_Face_1, URL_Face_2, URL_Face_3, URL_Face_4, URL_Face_5, URL_Face_6, ID_Categoria)
                    VALUES (%s, %s, %s, %s, %s, %s, %s, %s)
                """, (id_pacote, *dados, 3))
            else:
                print("Alguma face do dado está vazia. Dados não inseridos.")

            conn.commit()
            return redirect("/listar_pacotes")

        except Exception as e:
            conn.rollback()
            import traceback
            print("ERRO AO CRIAR PACOTE:")
            traceback.print_exc()
            return f"Erro ao criar pacote: {str(e)}", 500

        finally:
            conn.close()

    return render_template("novo_pacote.html", pacote={}, tabuleiro={}, peoes={}, dados=[{}]*6)

# ----------- ROTAS PARA EDIÇÃO ----------- #

@pacotes_bp.route("/editar_pacote/<int:id>", methods=["GET", "POST"])
#@admin_required
def editar_pacote(id):
    conn = get_connection()
    cursor = conn.cursor(as_dict=True)

    if request.method == "POST":
        nome = request.form["nome"]
        descricao = request.form["descricao"]
        eh_gratis = "eh_gratis" in request.form
        valor_moedas = request.form.get("valor_moedas", type=int, default=0)
        valor_gemas = request.form.get("valor_gemas", type=int, default=0)

        url_tabuleiro = request.form.get("url_tabuleiro", "").strip()
        peoes = {
            cor: request.form.get(f"url_peao_{cor}", "").strip() for cor in ["vermelho", "verde", "amarelo", "azul"]
        }
        dados = [request.form.get(f"url_face_{i}", "").strip() for i in range(1, 7)]

        try:
            # Atualizar Pacote
            cursor.execute("""
                UPDATE Pacote
                SET Nome=%s, Descricao=%s, EhGratis=%s, ValorMoedas=%s, ValorGemas=%s
                WHERE Id_Pacote=%s
            """, (nome, descricao, eh_gratis, valor_moedas, valor_gemas, id))

            # TABULEIRO
            cursor.execute("SELECT * FROM Tabuleiro WHERE Id_Pacote=%s", (id,))
            if cursor.fetchone():
                cursor.execute("UPDATE Tabuleiro SET URL_Tabuleiro=%s WHERE Id_Pacote=%s", (url_tabuleiro, id))
            elif url_tabuleiro:
                cursor.execute("""
                    INSERT INTO Tabuleiro (Id_Pacote, URL_Tabuleiro, ID_Categoria)
                    VALUES (%s, %s, 2)
                """, (id, url_tabuleiro))

            # PEAO
            for cor, url in peoes.items():
                cursor.execute("SELECT * FROM Peao WHERE Id_Pacote=%s AND Cor_Peao=%s", (id, cor))
                if cursor.fetchone():
                    cursor.execute("""
                        UPDATE Peao SET URL_Peao=%s
                        WHERE Id_Pacote=%s AND Cor_Peao=%s
                    """, (url, id, cor))
                elif url:
                    cursor.execute("""
                        INSERT INTO Peao (Id_Pacote, Cor_Peao, URL_Peao, ID_Categoria)
                        VALUES (%s, %s, %s, 1)
                    """, (id, cor, url))

            # DADO
            cursor.execute("SELECT * FROM Dado WHERE Id_Pacote=%s", (id,))
            if cursor.fetchone():
                cursor.execute("""
                    UPDATE Dado SET
                        URL_Face_1=%s,
                        URL_Face_2=%s,
                        URL_Face_3=%s,
                        URL_Face_4=%s,
                        URL_Face_5=%s,
                        URL_Face_6=%s
                    WHERE Id_Pacote=%s
                """, (*dados, id))
            elif all(dados):
                cursor.execute("""
                    INSERT INTO Dado (Id_Pacote, URL_Face_1, URL_Face_2, URL_Face_3, URL_Face_4, URL_Face_5, URL_Face_6, ID_Categoria)
                    VALUES (%s, %s, %s, %s, %s, %s, %s, 3)
                """, (id, *dados))

            conn.commit()
            return redirect("/listar_pacotes")

        except Exception as e:
            conn.rollback()
            import traceback
            print("ERRO AO EDITAR PACOTE:")
            traceback.print_exc()
            return f"Erro ao editar pacote: {str(e)}", 500

        finally:
            conn.close()

    # Se for GET, carrega os dados
    cursor.execute("SELECT * FROM Pacote WHERE Id_Pacote=%s", (id,))
    pacote = cursor.fetchone()

    cursor.execute("SELECT * FROM Tabuleiro WHERE Id_Pacote=%s", (id,))
    tabuleiro = cursor.fetchone() or {}

    cursor.execute("SELECT * FROM Peao WHERE Id_Pacote=%s", (id,))
    peao_rows = cursor.fetchall()
    peoes = {peao["Cor_Peao"]: peao for peao in peao_rows}

    cursor.execute("SELECT * FROM Dado WHERE Id_Pacote=%s", (id,))
    dado = cursor.fetchone() or {}

    dados = [
        dado.get(f"URL_Face_{i}", "") for i in range(1, 7)
    ] if dado else [{}]*6

    conn.close()

    return render_template("editar_pacote.html", pacote=pacote, tabuleiro=tabuleiro, peoes=peoes, dados=dados)


# ----------- ROTAS PARA EXCLUSÃO ----------- #
    
# Rota para excluir o pacote
@pacotes_bp.route('/deletar_pacote/<int:id>', methods=['POST'])
#@admin_required
def deletar_pacote(id):
    conn = get_connection()
    cursor = conn.cursor()

    try:
        # Verificar se o pacote está relacionado com alguma compra
        cursor.execute("SELECT COUNT(*) FROM Compra WHERE ID_Pacote = %s", (id,))
        compras_relacionadas = cursor.fetchone()[0]

        # Verificar se algum item do pacote está sendo usado por um jogador
        jogadores_relacionados = 0

        # Verificar Peões do pacote
        cursor.execute("SELECT ID_Peao FROM Peao WHERE ID_Pacote = %s", (id,))
        peaos = [row[0] for row in cursor.fetchall()]
        if peaos:
            format_strings = ','.join(['%s'] * len(peaos))
            cursor.execute(f"SELECT COUNT(*) FROM Jogadores WHERE ID_Peao_Equipado IN ({format_strings})", peaos)
            jogadores_relacionados += cursor.fetchone()[0]

        # Verificar Tabuleiros do pacote
        cursor.execute("SELECT ID_Tabuleiro FROM Tabuleiro WHERE ID_Pacote = %s", (id,))
        tabuleiros = [row[0] for row in cursor.fetchall()]
        if tabuleiros:
            format_strings = ','.join(['%s'] * len(tabuleiros))
            cursor.execute(f"SELECT COUNT(*) FROM Jogadores WHERE ID_Tabuleiro_Equipado IN ({format_strings})", tabuleiros)
            jogadores_relacionados += cursor.fetchone()[0]

        # Verificar Dados do pacote
        cursor.execute("SELECT ID_Dado FROM Dado WHERE ID_Pacote = %s", (id,))
        dados = [row[0] for row in cursor.fetchall()]
        if dados:
            format_strings = ','.join(['%s'] * len(dados))
            cursor.execute(f"SELECT COUNT(*) FROM Jogadores WHERE ID_Dado_Equipado IN ({format_strings})", dados)
            jogadores_relacionados += cursor.fetchone()[0]

        if compras_relacionadas > 0 or jogadores_relacionados > 0:
            # Atualizar a lista de pacotes mesmo sem excluir
            cursor.execute("SELECT * FROM Pacote")
            colunas = [desc[0] for desc in cursor.description]
            pacotes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
            conn.close()

            mensagem = "❌ Não é possível excluir este pacote, pois ele está vinculado a: "
            if compras_relacionadas > 0:
                mensagem += "uma ou mais compras"
            if compras_relacionadas > 0 and jogadores_relacionados > 0:
                mensagem += " e "
            if jogadores_relacionados > 0:
                mensagem += "um ou mais jogadores (itens equipados)"
            mensagem += "."

            return render_template(
                'listar_pacotes.html',
                pacotes=pacotes,
                mensagem=mensagem,
                tipo="danger"
            )

        # Deletar o pacote
        cursor.execute("DELETE FROM Pacote WHERE ID_Pacote = %s", (id,))
        conn.commit()

        # Atualizar lista de pacotes
        cursor.execute("SELECT * FROM Pacote")
        colunas = [desc[0] for desc in cursor.description]
        pacotes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_pacotes.html',
            pacotes=pacotes,
            mensagem="Pacote excluído com sucesso!",
            tipo="success"
        )

    except IntegrityError:
        conn.rollback()
        cursor.execute("SELECT * FROM Pacote")
        colunas = [desc[0] for desc in cursor.description]
        pacotes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_pacotes.html',
            pacotes=pacotes,
            mensagem="❌ Não foi possível excluir este pacote devido a dependências no banco de dados.",
            tipo="danger"
        )

    except Exception as e:
        conn.rollback()
        cursor.execute("SELECT * FROM Pacote")
        colunas = [desc[0] for desc in cursor.description]
        pacotes = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()

        return render_template(
            'listar_pacotes.html',
            pacotes=pacotes,
            mensagem=f"Erro ao tentar excluir o pacote: {str(e)}",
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
    pacote = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_pacote.html', pacote=pacote)


# ----------- ROTAS PARA O UNITY ----------- #

@pacotes_bp.route('/api/loja/<int:id_jogador>', methods=['GET'])
def listar_pacotes_disponiveis_api(id_jogador):
    try:
        conn = get_connection()
        cursor = conn.cursor()

        # Verifica se o jogador existe
        cursor.execute("SELECT 1 FROM Jogadores WHERE ID_Jogador = %s", (id_jogador,))
        if not cursor.fetchone():
            return jsonify({'erro': 'Jogador não encontrado'}), 404

        # Busca os pacotes ainda não comprados
        cursor.execute("""
            SELECT 
                p.ID_Pacote,
                p.NomePacote,
                p.Descricao,
                p.PrecoMoeda,
                p.PrecoGema
            FROM Pacote p
            WHERE p.ID_Pacote NOT IN (
                SELECT ID_Pacote FROM Compra WHERE ID_Jogador = %s
            )
        """, (id_jogador,))
        
        resultados = cursor.fetchall()
        colunas = [col[0] for col in cursor.description]

        pacotes_disponiveis = [dict(zip(colunas, linha)) for linha in resultados]

        conn.close()

        return jsonify({
            'ID_Jogador': id_jogador,
            'total_disponiveis': len(pacotes_disponiveis),
            'pacotes_disponiveis': pacotes_disponiveis
        }), 200

    except Exception as e:
        return jsonify({'erro': f'Erro ao buscar pacotes disponíveis: {str(e)}'}), 500

from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

jogadores_bp = Blueprint('jogadores', __name__)


# Rota para listar jogadores
@jogadores_bp.route('/listar_jogadores')
#@admin_required
def listar_jogadores():
    # Busca de jogadores:
    mensagem = request.args.get('mensagem')
    tipo = request.args.get('tipo')
    email_busca = request.args.get('email', '')  # valor padrão vazio

    conn = get_connection()
    cursor = conn.cursor()

    if email_busca:
        cursor.execute("SELECT * FROM Jogadores WHERE Email LIKE %s", (f"%{email_busca}%",))
    else:
        cursor.execute("SELECT * FROM Jogadores")

    colunas = [column[0] for column in cursor.description]
    jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()

    return render_template(
        'listar_jogadores.html',
        jogadores=jogadores,
        mensagem=mensagem,
        tipo=tipo,
        email=email_busca  
    )

# Rota para criação de novo jogador
@jogadores_bp.route('/novo_jogador', methods=['GET', 'POST'])
#@admin_required
def novo_jogador():
    conn = get_connection()
    cursor = conn.cursor()

    # Buscar itens com nome do pacote
    cursor.execute("""
        SELECT Peao.ID_Peao, Pacote.Nome
        FROM Peao
        JOIN Pacote ON Peao.ID_Pacote = Pacote.ID_Pacote
    """)
    peaos = cursor.fetchall()

    cursor.execute("""
        SELECT Tabuleiro.ID_Tabuleiro, Pacote.Nome
        FROM Tabuleiro
        JOIN Pacote ON Tabuleiro.ID_Pacote = Pacote.ID_Pacote
    """)
    tabuleiros = cursor.fetchall()

    cursor.execute("""
        SELECT Dado.ID_Dado, Pacote.Nome
        FROM Dado
        JOIN Pacote ON Dado.ID_Pacote = Pacote.ID_Pacote
    """)
    dados_skins = cursor.fetchall()

    if request.method == 'POST':
        dados = request.form

        id_peao = dados.get('ID_Peao') or (str(peaos[0][0]) if peaos else None)
        id_tabuleiro = dados.get('ID_Tabuleiro') or (str(tabuleiros[0][0]) if tabuleiros else None)
        id_dado = dados.get('ID_Dado') or (str(dados_skins[0][0]) if dados_skins else None)

        cursor.execute("""
            INSERT INTO Jogadores (
                NomeUsuario, Email, Senha, ID_Tabuleiro_Equipado, ID_Dado_Equipado, ID_Peao_Equipado,
                Tipo_User, ImagemUsuario, Moedas, Gemas, PartidasJogadas, Vitorias
            ) VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s, %s)
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            id_tabuleiro,
            id_dado,
            id_peao,
            dados.get('Tipo_User', 'user'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('PartidasJogadas', 0),
            dados.get('Vitorias', 0)
        ))

        conn.commit()
        conn.close()
        return redirect('/listar_jogadores?mensagem=Jogador criado com sucesso!&tipo=success')

    conn.close()
    return render_template(
        'novo_jogador.html',
        peaos=peaos,
        tabuleiros=tabuleiros,
        dados_skins=dados_skins
    )


# Rota para edição de jogador
@jogadores_bp.route('/editar_jogador/<int:id>', methods=['GET', 'POST'])
#@admin_required
def editar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()

    if request.method == 'POST':
        dados = request.form

        cursor.execute("""
            UPDATE Jogadores
            SET NomeUsuario=%s, Email=%s, Senha=%s,
                ID_Tabuleiro_Equipado=%s, ID_Dado_Equipado=%s, ID_Peao_Equipado=%s,
                Tipo_User=%s, ImagemUsuario=%s,
                Moedas=%s, Gemas=%s, PartidasJogadas=%s, Vitorias=%s
            WHERE ID_Jogador=%s
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('ID_Tabuleiro_Equipado'),
            dados.get('ID_Dado_Equipado'),
            dados.get('ID_Peao_Equipado'),
            dados.get('Tipo_User', 'user'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('PartidasJogadas', 0),
            dados.get('Vitorias', 0),
            id
        ))

        conn.commit()
        conn.close()
        return redirect('/listar_jogadores?mensagem=Jogador atualizado com sucesso!&tipo=success')

    else:
        # Buscar dados do jogador
        cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        jogador = dict(zip(colunas, cursor.fetchone()))

        # Buscar Peões com nome do Pacote
        cursor.execute("""
            SELECT Peao.ID_Peao, Pacote.Nome
            FROM Peao
            JOIN Pacote ON Peao.ID_Pacote = Pacote.ID_Pacote
        """)
        peaos = cursor.fetchall()

        # Buscar Tabuleiros com nome do Pacote
        cursor.execute("""
            SELECT Tabuleiro.ID_Tabuleiro, Pacote.Nome
            FROM Tabuleiro
            JOIN Pacote ON Tabuleiro.ID_Pacote = Pacote.ID_Pacote
        """)
        tabuleiros = cursor.fetchall()

        # Buscar Dados com nome do Pacote
        cursor.execute("""
            SELECT Dado.ID_Dado, Pacote.Nome
            FROM Dado
            JOIN Pacote ON Dado.ID_Pacote = Pacote.ID_Pacote
        """)
        dados_skins = cursor.fetchall()

        conn.close()
        return render_template(
            'editar_jogador.html',
            jogador=jogador,
            peaos=peaos,
            tabuleiros=tabuleiros,
            dados_skins=dados_skins
        )

# Rota para excluir jogador
@jogadores_bp.route('/deletar_jogador/<int:id>', methods=['POST'])
#@admin_required
def deletar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()

    try:
        # Verificar se o jogador está relacionado com alguma compra
        cursor.execute("SELECT COUNT(*) FROM Compra WHERE ID_Jogador = %s", (id,))
        compras_relacionadas = cursor.fetchone()[0]

        if compras_relacionadas > 0:
            # Jogador tem dependência — retornar lista com erro
            cursor.execute("SELECT * FROM Jogadores")
            colunas = [col[0] for col in cursor.description]
            jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
            conn.close()
            return render_template(
                'listar_jogadores.html',
                jogadores=jogadores,
                mensagem="Não é possível excluir o jogador pois ele está associado a uma ou mais compras.",
                tipo="danger"
            )

        # Deletar o jogador
        cursor.execute("DELETE FROM Jogadores WHERE ID_Jogador = %s", (id,))
        conn.commit()

        # Atualizar lista após exclusão
        cursor.execute("SELECT * FROM Jogadores")
        colunas = [col[0] for col in cursor.description]
        jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template(
            'listar_jogadores.html',
            jogadores=jogadores,
            mensagem="Jogador excluído com sucesso!",
            tipo="success"
        )
    except Exception as e:
        conn.rollback()
        conn.close()
        return render_template(
            'listar_jogadores.html',
            jogadores=[],
            mensagem="Erro ao tentar excluir o jogador.",
            tipo="danger"
        )


# Confirmação da exclusão do jogador
@jogadores_bp.route('/confirmar_delete_jogador/<int:id>')
#@admin_required
def confirmar_delete_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Jogador não encontrado", 404
    colunas = [column[0] for column in cursor.description]
    jogador = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_jogador.html', jogador=jogador)


# ----------- ROTAS PARA O UNITY ----------- #

# Rota para cadastro do jogador
from flask import jsonify, request

@jogadores_bp.route('/api/registrar_usuario', methods=['POST'])
def registrar_usuario_api():
    conn = get_connection()
    cursor = conn.cursor()

    try:
        dados = request.get_json()

        nome = dados.get('NomeUsuario')
        email = dados.get('Email')
        senha = dados.get('Senha')

        # Verificação básica de campos obrigatórios
        if not nome or not email or not senha:
            return jsonify({'erro': 'Nome, email e senha são obrigatórios.'}), 400

        # Inserção no banco
        cursor.execute("""
            INSERT INTO Jogadores (
                NomeUsuario, Email, Senha, 
                ID_Tabuleiro_Equipado, ID_Dado_Equipado, ID_Peao_Equipado,
                Tipo_User, ImagemUsuario, Moedas, Gemas, PartidasJogadas, Vitorias
            ) VALUES (%s, %s, %s, NULL, NULL, NULL, %s, NULL, 0, 0, 0, 0)
        """, (
            nome,
            email,
            senha,
            'user'
        ))

        conn.commit()
        conn.close()

        return jsonify({'mensagem': 'Usuário registrado com sucesso!'}), 201

    except Exception as e:
        conn.rollback()
        conn.close()
        return jsonify({'erro': str(e)}), 500


# Rota para registrar as gemas compradas
@jogadores_bp.route('/api/comprar_gemas', methods=['POST'])
def comprar_gemas_api():
    try:
        dados = request.get_json()
        jogador_id = dados.get('ID_Jogador')
        quantidade = int(dados.get('quantidade', 0))

        if not jogador_id or quantidade <= 0:
            return jsonify({'erro': 'Dados inválidos'}), 400

        conn = get_connection()
        cursor = conn.cursor()

        # Atualizar as gemas somando a quantidade comprada
        cursor.execute("""
            UPDATE Jogadores
            SET Gemas = ISNULL(Gemas, 0) + %s
            WHERE ID_Jogador = %s
        """, (quantidade, jogador_id))
        conn.commit()

        # Buscar a nova quantidade total de gemas
        cursor.execute("SELECT Gemas FROM Jogadores WHERE ID_Jogador = %s", (jogador_id,))
        resultado = cursor.fetchone()
        conn.close()

        nova_quantidade = resultado[0] if resultado else 0

        return jsonify({
            'mensagem': 'Compra realizada com sucesso.',
            'Gemas_totais': nova_quantidade
        }), 200

    except Exception as e:
        return jsonify({'erro': f'Erro ao processar a compra: {str(e)}'}), 500
    

# Rota para listar os pacotes comprados pelo jogador
@jogadores_bp.route('/api/inventario/<int:id_jogador>', methods=['GET'])
def listar_pacotes_comprados_api(id_jogador):
    try:
        conn = get_connection()
        cursor = conn.cursor()

        # Verifica se o jogador existe
        cursor.execute("SELECT 1 FROM Jogadores WHERE ID_Jogador = %s", (id_jogador,))
        if not cursor.fetchone():
            return jsonify({'erro': 'Jogador não encontrado'}), 404

        # Busca os pacotes comprados
        cursor.execute("""
            SELECT 
                c.ID_Compra,
                c.DataCompra,
                p.ID_Pacote,
                p.NomePacote,
                p.Descricao,
                p.PrecoMoeda,
                p.PrecoGema
            FROM Compra c
            INNER JOIN Pacote p ON c.ID_Pacote = p.ID_Pacote
            WHERE c.ID_Jogador = %s
            ORDER BY c.DataCompra DESC
        """, (id_jogador,))
        
        resultados = cursor.fetchall()
        colunas = [col[0] for col in cursor.description]

        pacotes = [dict(zip(colunas, linha)) for linha in resultados]

        conn.close()

        return jsonify({
            'ID_Jogador': id_jogador,
            'total_pacotes': len(pacotes),
            'pacotes_comprados': pacotes
        }), 200

    except Exception as e:
        return jsonify({'erro': f'Erro ao buscar pacotes: {str(e)}'}), 500


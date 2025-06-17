from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

partidas_bp = Blueprint('partidas', __name__)

# Rota para listar partidas
@partidas_bp.route('/listar_partidas')
#@admin_required
def listar_partidas():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Partida")
    colunas = [column[0] for column in cursor.description]
    partidas = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_partidas.html', partidas=partidas)


# Rota para detalhar a partida
@partidas_bp.route('/detalhes_partida/<int:id_partida>')
def detalhes_partida(id_partida):
    conn = get_connection()
    cursor = conn.cursor()

    cursor.execute("""
        SELECT pj.ID_Partida, pj.ID_Jogador, pj.PosicaoFinal, pj.CorPeaoNaPartida, j.Email
        FROM PartidaJogadores pj
        JOIN Jogadores j ON pj.ID_Jogador = j.ID_Jogador
        WHERE pj.ID_Partida = ?
    """, (id_partida,))

    colunas = [column[0] for column in cursor.description]
    historico = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()

    return render_template('detalhes_partida.html', historico=historico, id_partida=id_partida)



# ----------- ROTAS PARA O UNITY ----------- #

'''@partidas_bp.route('/api/registrar_partida', methods=['POST'])
def registrar_partida_api():
    try:
        dados = request.get_json()

        id_vencedor = dados.get('ID_Vencedor')
        jogadores = dados.get('jogadores')

        if not id_vencedor or not jogadores or not isinstance(jogadores, list):
            return jsonify({'erro': 'Dados inválidos'}), 400

        conn = get_connection()
        cursor = conn.cursor()

        # 1. Inserir nova partida e obter o ID gerado
        cursor.execute("INSERT INTO Partida (ID_Vencedor) OUTPUT INSERTED.ID_Partida VALUES (%s)", (id_vencedor,))
        id_partida = cursor.fetchone()[0]

        # 2. Inserir jogadores na tabela de junção e atualizar estatísticas
        for jogador in jogadores:
            id_jogador = jogador['ID_Jogador']
            posicao = jogador.get('PosicaoFinal')
            cor_peao = jogador.get('CorPeaoNaPartida')

            # Inserir na tabela PartidaJogadores
            cursor.execute("""
                INSERT INTO PartidaJogadores (ID_Partida, ID_Jogador, PosicaoFinal, CorPeaoNaPartida)
                VALUES (%s, %s, %s, %s)
            """, (id_partida, id_jogador, posicao, cor_peao))

            # Atualizar PartidasJogadas +1
            cursor.execute("""
                UPDATE Jogadores
                SET PartidasJogadas = ISNULL(PartidasJogadas, 0) + 1
                WHERE ID_Jogador = %s
            """, (id_jogador,))

            # Atualizar Moedas: 100 se vencedor, 10 se não
            moedas = 100 if id_jogador == id_vencedor else 10
            cursor.execute("""
                UPDATE Jogadores
                SET Moedas = ISNULL(Moedas, 0) + %s
                WHERE ID_Jogador = %s
            """, (moedas, id_jogador))

        # 3. Atualizar Vitorias +1 para o vencedor
        cursor.execute("""
            UPDATE Jogadores
            SET Vitorias = ISNULL(Vitorias, 0) + 1
            WHERE ID_Jogador = %s
        """, (id_vencedor,))

        conn.commit()
        conn.close()

        return jsonify({
            'mensagem': 'Partida registrada com sucesso!',
            'ID_Partida': id_partida
        }), 201

    except Exception as e:
        return jsonify({'erro': f'Erro ao registrar partida: {str(e)}'}), 500'''

partidas_bp = Blueprint('partidas', __name__)

@partidas_bp.route('/api/registrar_partida', methods=['POST'])
def registrar_partida_api():
    try:
        dados = request.get_json(force=True)  # força o parsing mesmo que o content-type não esteja perfeito

        id_vencedor = dados.get('ID_Vencedor')
        jogadores = dados.get('jogadores')

        # Verificação de formato mínimo
        if id_vencedor is None or jogadores is None or not isinstance(jogadores, list):
            return jsonify({'erro': 'JSON inválido ou campos faltando'}), 400

        # Garantir que id_vencedor seja inteiro
        try:
            id_vencedor = int(id_vencedor)
        except ValueError:
            return jsonify({'erro': 'ID_Vencedor precisa ser número inteiro'}), 400

        conn = get_connection()
        cursor = conn.cursor()

        # 1. Inserir nova partida
        cursor.execute("INSERT INTO Partida (ID_Vencedor) OUTPUT INSERTED.ID_Partida VALUES (%s)", (id_vencedor,))
        id_partida = cursor.fetchone()[0]

        # 2. Inserir os jogadores
        for jogador in jogadores:
            try:
                id_jogador = int(jogador.get('ID_Jogador'))
                posicao = jogador.get('PosicaoFinal')
                cor_peao = jogador.get('CorPeaoNaPartida')

                cursor.execute("""
                    INSERT INTO PartidaJogadores (ID_Partida, ID_Jogador, PosicaoFinal, CorPeaoNaPartida)
                    VALUES (%s, %s, %s, %s)
                """, (id_partida, id_jogador, posicao, cor_peao))

                # Atualizar estatísticas
                cursor.execute("""
                    UPDATE Jogadores
                    SET PartidasJogadas = ISNULL(PartidasJogadas, 0) + 1
                    WHERE ID_Jogador = %s
                """, (id_jogador,))

                moedas = 100 if id_jogador == id_vencedor else 10
                cursor.execute("""
                    UPDATE Jogadores
                    SET Moedas = ISNULL(Moedas, 0) + %s
                    WHERE ID_Jogador = %s
                """, (moedas, id_jogador))

            except Exception as e:
                return jsonify({'erro': f'Erro ao processar jogador: {str(e)}'}), 500

        # 3. Atualizar as vitórias do vencedor
        cursor.execute("""
            UPDATE Jogadores
            SET Vitorias = ISNULL(Vitorias, 0) + 1
            WHERE ID_Jogador = %s
        """, (id_vencedor,))

        conn.commit()
        conn.close()

        return jsonify({'mensagem': 'Partida registrada com sucesso!', 'ID_Partida': id_partida}), 201

    except Exception as e:
        return jsonify({'erro': f'Erro geral na API: {str(e)}'}), 500


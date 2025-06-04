from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from datetime import datetime
from pymssql import IntegrityError
from functools import wraps
import pymssql
import json
import os
import requests
import base64
# from dotenv import load_dotenv

app = Flask(__name__)

#load_dotenv()

# ----------- CONFIGURAÇÕES ----------- #
#app.secret_key = 'chave_super_secreta_segura'

IMGUR_CLIENT_ID = os.environ.get("IMGUR_CLIENT_ID")

# Upload das imagens
def upload_para_imgur(imagem):
    if imagem:
        conteudo = imagem.read()
        imagem_base64 = base64.b64encode(conteudo).decode('utf-8')
        headers = {"Authorization": f"Client-ID {IMGUR_CLIENT_ID}"}
        data = {'image': imagem_base64}
        response = requests.post("https://api.imgur.com/3/image", headers=headers, data=data)
        if response.status_code == 200:
            return response.json()['data']['link']
        else:
            print("Erro ao fazer upload no Imgur:", response.status_code, response.text)
    return None

# Filtro para formato de data
@app.template_filter('format_datetime')
def format_datetime(value):
    if value is None:
        return '--'
    if isinstance(value, datetime):
        return value.strftime('%d/%m/%y %H:%M')
    return value

# Conexão com SQL
def get_connection():
    return pymssql.connect(
        server=os.getenv("DB_SERVER"),
        user=os.getenv("DB_USERNAME"),
        password=os.getenv("DB_PASSWORD"),
        database=os.getenv("DB_NAME"),
        port=1433
    )

# ----------- ROTA DE LOGIN/LOGOUT ----------- #
'''@app.route('/login', methods=['GET', 'POST'])
def login():
    if request.method == 'POST':
        email = request.form['email']
        senha = request.form['senha']

        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM Jogadores WHERE Email=%s AND Senha=%s", (email, senha))
        usuario = cursor.fetchone()
        conn.close()

        if usuario:
            # Verifica se é admin antes de definir sessão e exibir mensagem
            if usuario[5] == 'admin':  # Coluna Tipo_User
                session['usuario_id'] = usuario[0]
                session['tipo_user'] = usuario[5]
                flash('Login realizado com sucesso!', 'success')
                return redirect(url_for('home'))
            else:
                flash('Acesso restrito: apenas administradores podem acessar este painel.', 'danger')
                return redirect(url_for('login'))
        else:
            flash('Email ou senha inválidos.', 'danger')
            return redirect(url_for('login'))
    
    return render_template('login.html')


# Rota para logout  
@app.route('/logout')
def logout():
    session.clear()
    flash("Você saiu da conta.", "info")
    return redirect(url_for('login'))

# Decorators
def admin_required(f):
    @wraps(f)
    def decorated_function(*args, **kwargs):
        if 'usuario_id' not in session:
            flash("Faça login para continuar.", "warning")
            return redirect(url_for('login'))
        if session.get('tipo_user') != 'admin':
            flash("Acesso restrito a administradores.", "danger")
            return redirect(url_for('login'))
        return f(*args, **kwargs)
    return decorated_function'''

# ----------- ROTAS PARA HOMEPAGE ----------- #
@app.route('/')
#@admin_required
def home():
    return render_template('index.html')

# ----------- ROTAS DE ITENS----------- #

# Rota para listar temas
@app.route('/listar_temas')
#@admin_required
def listar_temas():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_temas.html', itens=resultado)

# Rota para criar temas
@app.route('/novo_tema', methods=['GET', 'POST'])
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
@app.route('/editar_tema/<int:id>', methods=['GET', 'POST'])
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
    
# Rota para excluir tema
@app.route('/deletar_tema/<int:id>', methods=['POST'])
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

# Confirmar exclusão do item
@app.route('/confirmar_delete_tema/<int:id>')
#@admin_required
def confirmar_delete_tema(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens WHERE ID_Item = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Tema não encontrado", 404
    colunas = [column[0] for column in cursor.description]
    item = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_tema.html', item=item)

# ----------- ROTAS DE JOGADORES ----------- #

# Rota para listar jogadores
@app.route('/listar_jogadores')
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


# Rota para criar novo jogador
@app.route('/novo_jogador', methods=['GET', 'POST'])
#@admin_required
def novo_jogador():
    conn = get_connection()
    cursor = conn.cursor()

    # Buscar tabuleiros, dados e peao para preencher o dropdown
    cursor.execute("SELECT ID_Tabuleiro_Equipado, Nome FROM Tabuleiro")
    tabuleiros = cursor.fetchall()
    cursor.execute("SELECT ID_Dado_Equipado, Nome FROM Dado")
    tabuleiros = cursor.fetchall()
    cursor.execute("SELECT ID_Tabuleiro_Equipado, Nome FROM Tabuleiro")
    tabuleiros = cursor.fetchall()

    if request.method == 'POST':
        dados = request.form

        # Se nenhum equipamento for selecionado, usa o primeiro da lista (se existir)
        id_tabuleiro = dados.get('Id_Skin') or (str(skins[0][0]) if skins else None)
        id_dado = dados.get('Id_Skin') or (str(skins[0][0]) if skins else None)
        id_peao = dados.get('Id_Skin') or (str(skins[0][0]) if skins else None)

        cursor.execute("""
            INSERT INTO Jogadores (
                NomeUsuario, Email, Senha, ID_Tabuleiro_Equipado, ID_Dado_Equipado, ID_Peao_Equipado, Tipo_User, ImagemUsuario,
                Moedas, Gemas, PartidasJogadas, Vitorias
            ) VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s, %s)
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            id_skin,
            dados.get('Tipo_User'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0)
        ))

        conn.commit()
        conn.close()
        return redirect('/listar_jogadores?mensagem=Jogador criado com sucesso!&tipo=success')

    conn.close()
    return render_template('novo_jogador.html', skins=skins)

# Rota para editar jogador
@app.route('/editar_jogador/<int:id>', methods=['GET', 'POST'])
#@admin_required
def editar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Jogadores SET NomeUsuario=%s, Email=%s, Senha=%s, Id_Skin=%s, Tipo_User=%s, ImagemUsuario=%s, Moedas=%s, Gemas=%s, Partidas=%s, Vitorias=%s
            WHERE ID_Jogador=%s
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('Id_Skin'),
            dados.get('Tipo_User'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0),
            id
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_jogadores?mensagem=Jogador atualizado com sucesso!&tipo=success')
    else:
        # Buscar os dados do jogador
        cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        jogador = dict(zip(colunas, cursor.fetchone()))

        # Buscar todas as skins disponíveis
        cursor.execute("SELECT ID_Item, Nome FROM Itens")
        skins = cursor.fetchall()

        conn.close()
        return render_template('editar_jogador.html', jogador=jogador, skins=skins)

# Rota para excluir jogador
@app.route('/deletar_jogador/<int:id>', methods=['POST'])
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
@app.route('/confirmar_delete_jogador/<int:id>')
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

# ----------- ROTAS DE COMPRAS ----------- #

# Rota para listar compras
@app.route('/listar_compras')
#@admin_required
def listar_compras():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Compra")
    colunas = [column[0] for column in cursor.description]
    compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_compras.html', compras=compras)

# Rota para criar nova compra
@app.route('/nova_compra', methods=['GET', 'POST'])
#@admin_required
def nova_compra():
    conn = get_connection()
    cursor = conn.cursor()

    # Buscar temas para preencher o dropdown
    cursor.execute("SELECT ID_Item, Nome FROM Itens")
    skins = cursor.fetchall()

    # Buscar jogadores para preencher o dropdown
    cursor.execute("SELECT ID_Jogador, NomeUsuario FROM Jogadores")
    jogadores = cursor.fetchall()

    if request.method == 'POST':
        dados = request.form

        # Se nenhum ID de skin ou jogadir for selecionado, usa a primeira da lista
        id_skin = dados.get('Id_Skin') or (str(skins[0][0]) if skins else None)
        id_jogador = dados.get('Id_Jogador') or (str(jogadores[0][0]) if jogadores else None)

        cursor.execute("""
            INSERT INTO Compra (ID_Jogador, ID_Item)
            VALUES (%s, %s)
        """, (
            id_jogador,
            id_skin
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra registrada com sucesso!", tipo="success")
    return render_template('nova_compra.html', skins=skins, jogadores=jogadores)

# Rota para editar compra
@app.route('/editar_compra/<int:id>', methods=['GET', 'POST'])
#@admin_required
def editar_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Compra SET ID_Jogador = %s, ID_Item = %s
            WHERE ID_Compra = %s
        """, (
            dados['ID_Jogador'],
            dados['ID_Item'],
            id
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra atualizada com sucesso!", tipo="success")
    else:
        # Buscar dados da compra
        cursor.execute("SELECT * FROM Compra WHERE ID_Compra = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        compra = dict(zip(colunas, cursor.fetchone()))

        # Buscar os temas disponíveis
        cursor.execute("SELECT ID_Item, Nome FROM Itens")
        itens = cursor.fetchall()

        # Buscar os jogadores disponíveis
        cursor.execute("SELECT ID_Jogador, NomeUsuario FROM Jogadores")
        jogadores = cursor.fetchall()

        conn.close()
        return render_template('editar_compra.html', compra=compra, jogadores=jogadores, itens=itens)

# Rota para excluir compra
@app.route('/deletar_compra/<int:id>', methods=['POST'])
#@admin_required
def deletar_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Compra WHERE ID_Compra = %s", (id,))
    conn.commit()
    cursor.execute("SELECT * FROM Compra")
    colunas = [column[0] for column in cursor.description]
    compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_compras.html', compras=compras, mensagem="Compra excluída com sucesso!", tipo="success")

# Confirmação da exclusão da compra
@app.route('/confirmar_delete_compra/<int:id>')
#@admin_required
def confirmar_delete_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Compra WHERE ID_COmpra = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Compra não encontrada", 404
    colunas = [column[0] for column in cursor.description]
    compra = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_compra.html', compra=compra)


# ----------- ROTAS PARA LISTAR PARTIDAS E HISTORICO ----------- #

# Rota para listar partidas
'''@app.route('/listar_partidas')
#@admin_required
def listar_partidas():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Partida")
    colunas = [column[0] for column in cursor.description]
    partidas = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_partidas.html', partidas=partidas)'''

# Rota para listar histórico
@app.route('/listar_historico')
#@admin_required
def listar_historico():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Historico")
    colunas = [column[0] for column in cursor.description]
    historico = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_historico.html', historico=historico)

# ----------- CHAMADA DA API ----------- #
if __name__ == '__main__':
    app.run(debug=True)
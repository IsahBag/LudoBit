from .home import home_bp
from .login import login_bp
from .pacotes import pacotes_bp
from .jogadores import jogadores_bp
from .partidas import partidas_bp
from .compras import compras_bp


def blueprints(app):
    app.register_blueprint(home_bp)
    app.register_blueprint(login_bp)
    app.register_blueprint(pacotes_bp)
    app.register_blueprint(jogadores_bp)
    app.register_blueprint(partidas_bp)
    app.register_blueprint(compras_bp)
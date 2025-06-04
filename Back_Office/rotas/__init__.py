from .home import home_bp
from .jogadores import jogadores_bp
from .partidas import partidas_bp

def blueprints(app):
    app.register_blueprint(home_bp)
    app.register_blueprint(jogadores_bp)
    app.register_blueprint(partidas_bp)


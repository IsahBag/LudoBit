from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

home_bp = Blueprint('home', __name__)

@home_bp.route('/')
#@admin_required
def home():
    return render_template('index.html')
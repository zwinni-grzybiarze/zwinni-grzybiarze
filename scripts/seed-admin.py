#!/usr/bin/env python3
import base64
import hashlib
import os
import re
import secrets
import sqlite3
import sys


DATABASE_PATH = "/data/onlyshrooms.db"
PASSWORD_ITERATIONS = 100_000


def required(name, trim=True):
    value = os.environ.get(name, "")
    if trim:
        value = value.strip()
    if not value:
        raise ValueError(f"{name} must be set")
    return value


def password_hash(password):

    salt = secrets.token_bytes(16)
    derived_key = hashlib.pbkdf2_hmac(
        "sha256", password.encode("utf-8"), salt, PASSWORD_ITERATIONS, dklen=32
    )
    return (
        f"pbkdf2${PASSWORD_ITERATIONS}$"
        f"{base64.b64encode(salt).decode('ascii')}$"
        f"{base64.b64encode(derived_key).decode('ascii')}"
    )


def main():
    email = required("ADMIN_SEED_EMAIL").lower()
    password = required("ADMIN_SEED_PASSWORD", trim=False)
    first_name = os.environ.get("ADMIN_SEED_FIRST_NAME", "Development").strip()
    last_name = os.environ.get("ADMIN_SEED_LAST_NAME", "Admin").strip()
    if len(email) > 200 or re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s]+", email) is None:
        raise ValueError("ADMIN_SEED_EMAIL must be a valid email address (max 200 characters)")
    if not first_name or len(first_name) > 100 or not last_name or len(last_name) > 100:
        raise ValueError("Admin names must be 1-100 characters")
    hashed_password = password_hash(password)

    if not os.path.isfile(DATABASE_PATH):
        raise FileNotFoundError(
            f"{DATABASE_PATH} does not exist; start the app first so it can create and migrate the database"
        )

    connection = sqlite3.connect(DATABASE_PATH, timeout=30)
    try:
        columns = {
            row[1] for row in connection.execute("PRAGMA table_info('Grzybiarze')")
        }
        required_columns = {
            "Email",
            "Imie",
            "Nazwisko",
            "PasswordHash",
            "EmailConfirmed",
            "EmailConfirmationTokenHash",
            "EmailConfirmationTokenExpiresUtc",
            "PasswordResetTokenHash",
            "PasswordResetTokenExpiresUtc",
            "PendingEmail",
            "Rola",
        }
        if not required_columns.issubset(columns):
            raise RuntimeError(
                "Grzybiarze table is missing expected columns; ensure app migrations completed"
            )

        connection.execute("BEGIN IMMEDIATE")
        existing = connection.execute(
            "SELECT Id FROM Grzybiarze WHERE lower(Email) = ?", (email,)
        ).fetchone()
        profile = (
            email,
            first_name,
            last_name,
            hashed_password,
        )
        if existing:
            connection.execute(
                """
                UPDATE Grzybiarze
                SET Email = ?, Imie = ?, Nazwisko = ?, PasswordHash = ?,
                    EmailConfirmed = 1, EmailConfirmationTokenHash = NULL,
                    EmailConfirmationTokenExpiresUtc = NULL,
                    PasswordResetTokenHash = NULL, PasswordResetTokenExpiresUtc = NULL,
                    PendingEmail = NULL, Rola = 'Admin'
                WHERE Id = ?
                """,
                (*profile, existing[0]),
            )
            operation = "updated"
        else:
            connection.execute(
                """
                INSERT INTO Grzybiarze (
                    Email, Imie, Nazwisko, PasswordHash, EmailConfirmed,
                    EmailConfirmationTokenHash, EmailConfirmationTokenExpiresUtc,
                    PasswordResetTokenHash, PasswordResetTokenExpiresUtc, PendingEmail, Rola
                )
                VALUES (?, ?, ?, ?, 1, NULL, NULL, NULL, NULL, NULL, 'Admin')
                """,
                profile,
            )
            operation = "created"

        connection.commit()
        print(f"Admin account {operation}: {email}")
    except Exception:
        connection.rollback()
        raise
    finally:
        connection.close()


if __name__ == "__main__":
    try:
        main()
    except (OSError, sqlite3.Error, RuntimeError, ValueError) as error:
        print(f"Admin seeding failed: {error}", file=sys.stderr)
        sys.exit(1)

-- Fails with a unique violation when someone already has the username or the email.
CREATE OR REPLACE PROCEDURE add_user(
    p_username text,
    p_normalized_username text,
    p_email text,
    p_normalized_email text,
    p_password_hash text,
    OUT p_id integer)
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO users (username, normalized_username, email, normalized_email, password_hash)
    VALUES (p_username, p_normalized_username, p_email, p_normalized_email, p_password_hash)
    RETURNING id INTO p_id;
END;
$$;

CREATE OR REPLACE PROCEDURE save_lockout(
    p_user_id integer,
    p_failed_sign_ins integer,
    p_locked_until timestamptz)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE users
    SET failed_sign_ins = p_failed_sign_ins, locked_until = p_locked_until
    WHERE id = p_user_id;
END;
$$;

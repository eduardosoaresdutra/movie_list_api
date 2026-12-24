-- Whoever creates a group is its first member.
CREATE OR REPLACE PROCEDURE create_group(
    p_name text,
    p_creator_id integer,
    OUT p_id integer)
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO groups (name) VALUES (p_name) RETURNING id INTO p_id;
    INSERT INTO group_members (group_id, user_id) VALUES (p_id, p_creator_id);
END;
$$;

-- p_invited is false when the user already has an invitation to the group.
CREATE OR REPLACE PROCEDURE invite_to_group(
    p_group_id integer,
    p_user_id integer,
    p_invited_by_id integer,
    OUT p_invited boolean)
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO invitations (group_id, user_id, invited_by_id)
    VALUES (p_group_id, p_user_id, p_invited_by_id)
    ON CONFLICT DO NOTHING;
    p_invited := FOUND;
END;
$$;

-- Deleting the invitation comes first, so nobody can join without one or use one twice.
CREATE OR REPLACE PROCEDURE accept_invitation(
    p_group_id integer,
    p_user_id integer,
    OUT p_accepted boolean)
LANGUAGE plpgsql AS $$
BEGIN
    DELETE FROM invitations WHERE group_id = p_group_id AND user_id = p_user_id;
    p_accepted := FOUND;
    IF p_accepted THEN
        INSERT INTO group_members (group_id, user_id) VALUES (p_group_id, p_user_id) ON CONFLICT DO NOTHING;
    END IF;
END;
$$;

CREATE OR REPLACE PROCEDURE decline_invitation(
    p_group_id integer,
    p_user_id integer,
    OUT p_declined boolean)
LANGUAGE plpgsql AS $$
BEGIN
    DELETE FROM invitations WHERE group_id = p_group_id AND user_id = p_user_id;
    p_declined := FOUND;
END;
$$;

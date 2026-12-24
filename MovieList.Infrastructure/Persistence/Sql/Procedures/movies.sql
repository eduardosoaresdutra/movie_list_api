-- p_image_type and p_image are both null for a movie without an image.
CREATE OR REPLACE PROCEDURE add_movie(
    p_group_id integer,
    p_title text,
    p_description text,
    p_genre text,
    p_added_by_id integer,
    p_image_type text,
    p_image bytea,
    OUT p_id integer,
    OUT p_created_at timestamptz)
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO movies (group_id, title, description, genre, added_by_id, image_type)
    VALUES (p_group_id, p_title, p_description, p_genre, p_added_by_id, p_image_type)
    RETURNING id, created_at INTO p_id, p_created_at;

    IF p_image IS NOT NULL THEN
        INSERT INTO movie_images (movie_id, content) VALUES (p_id, p_image);
    END IF;
END;
$$;

-- In the procedures below, p_found is false when the group has no such movie.

-- Replaces the user's earlier vote. One statement, so two votes at the same moment cannot collide.
CREATE OR REPLACE PROCEDURE set_vote(
    p_group_id integer,
    p_movie_id integer,
    p_user_id integer,
    p_score integer,
    OUT p_found boolean)
LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO votes (movie_id, user_id, score)
    SELECT id, p_user_id, p_score FROM movies WHERE id = p_movie_id AND group_id = p_group_id
    ON CONFLICT (movie_id, user_id) DO UPDATE SET score = excluded.score;
    p_found := FOUND;
END;
$$;

CREATE OR REPLACE PROCEDURE set_watched(
    p_group_id integer,
    p_movie_id integer,
    p_watched boolean,
    OUT p_found boolean)
LANGUAGE plpgsql AS $$
BEGIN
    UPDATE movies SET watched = p_watched WHERE id = p_movie_id AND group_id = p_group_id;
    p_found := FOUND;
END;
$$;

-- The votes and the image go with the movie.
CREATE OR REPLACE PROCEDURE remove_movie(
    p_group_id integer,
    p_movie_id integer,
    OUT p_found boolean)
LANGUAGE plpgsql AS $$
BEGIN
    DELETE FROM movies WHERE id = p_movie_id AND group_id = p_group_id;
    p_found := FOUND;
END;
$$;

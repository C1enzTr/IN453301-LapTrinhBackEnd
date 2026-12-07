CREATE TABLE IF NOT EXISTS email_log (
    registration_id INT PRIMARY KEY REFERENCES registrations (id),
    sent_at         TIMESTAMPTZ NOT NULL DEFAULT now()
);

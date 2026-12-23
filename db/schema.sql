--
-- PostgreSQL database dump
--

\restrict J22O6lLwNXeThewsWlROQR2bokohv6RE0VkKzr0IoMiQDjGPQrYwlMEbxVZrNKA

-- Dumped from database version 17.12
-- Dumped by pg_dump version 17.12

SET statement_timeout = 0;
SET lock_timeout = 0;
SET idle_in_transaction_session_timeout = 0;
SET transaction_timeout = 0;
SET client_encoding = 'UTF8';
SET standard_conforming_strings = on;
SELECT pg_catalog.set_config('search_path', '', false);
SET check_function_bodies = false;
SET xmloption = content;
SET client_min_messages = warning;
SET row_security = off;

SET default_tablespace = '';

SET default_table_access_method = heap;

--
-- Name: account; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.account (
    id text NOT NULL,
    account_id text NOT NULL,
    provider_id text NOT NULL,
    user_id text NOT NULL,
    access_token text,
    refresh_token text,
    id_token text,
    access_token_expires_at timestamp with time zone,
    refresh_token_expires_at timestamp with time zone,
    scope text,
    password text,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone NOT NULL
);


--
-- Name: account_deletion_requests; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.account_deletion_requests (
    user_id text NOT NULL,
    requested_at text NOT NULL,
    delete_after text NOT NULL
);


--
-- Name: agent_threads; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.agent_threads (
    id text NOT NULL,
    project_id text NOT NULL,
    user_id text NOT NULL,
    title text NOT NULL,
    suggestion_position integer,
    suggestion_started_at text,
    suggested_question text
);


--
-- Name: agent_turns; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.agent_turns (
    id text NOT NULL,
    thread_id text NOT NULL,
    "position" integer NOT NULL,
    question text NOT NULL,
    answer text NOT NULL,
    status text NOT NULL,
    activity text NOT NULL,
    pending_action text,
    error text,
    updated_at text NOT NULL,
    rating text,
    started_at text
);


--
-- Name: ai_matches; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_matches (
    id text NOT NULL,
    observation_id text NOT NULL,
    name text NOT NULL,
    domain text NOT NULL,
    own boolean NOT NULL,
    mentioned boolean NOT NULL,
    cited boolean NOT NULL,
    first_mention integer
);


--
-- Name: ai_observations; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_observations (
    id text NOT NULL,
    run_id text NOT NULL,
    prompt_id text NOT NULL,
    engine text NOT NULL,
    branded boolean NOT NULL,
    status text DEFAULT 'pending'::text NOT NULL,
    collected_at text,
    answer_markdown text,
    error text
);


--
-- Name: ai_prompts; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_prompts (
    id text NOT NULL,
    tracker_id text NOT NULL,
    topic text NOT NULL,
    text text NOT NULL,
    paused boolean DEFAULT false NOT NULL,
    archived boolean DEFAULT false NOT NULL,
    created_at text NOT NULL
);


--
-- Name: ai_runs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_runs (
    id text NOT NULL,
    tracker_id text NOT NULL,
    project_id text NOT NULL,
    trigger text NOT NULL,
    status text DEFAULT 'queued'::text NOT NULL,
    location_code integer NOT NULL,
    language_code text NOT NULL,
    created_at text NOT NULL,
    completed_at text
);


--
-- Name: ai_sources; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_sources (
    id text NOT NULL,
    observation_id text NOT NULL,
    url text NOT NULL,
    domain text NOT NULL,
    title text,
    "position" integer NOT NULL
);


--
-- Name: ai_trackers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ai_trackers (
    id text NOT NULL,
    project_id text NOT NULL,
    enabled boolean DEFAULT false NOT NULL,
    chatgpt boolean DEFAULT true NOT NULL,
    gemini boolean DEFAULT false NOT NULL,
    google_ai_overview boolean DEFAULT false NOT NULL,
    location_code integer DEFAULT 2840 NOT NULL,
    language_code text DEFAULT 'en'::text NOT NULL,
    schedule_interval text DEFAULT 'weekly'::text NOT NULL,
    next_check_at text,
    last_skip_reason text,
    created_at text NOT NULL,
    claude boolean DEFAULT false NOT NULL,
    perplexity boolean DEFAULT false NOT NULL,
    google_ai_mode boolean DEFAULT false NOT NULL
);


--
-- Name: analytics_key_connections; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.analytics_key_connections (
    id text NOT NULL,
    project_id text NOT NULL,
    organization_id text NOT NULL,
    provider text NOT NULL,
    host text NOT NULL,
    encrypted_api_key text,
    api_key_hint text,
    site_id text NOT NULL,
    site_name text NOT NULL,
    time_zone text NOT NULL,
    connected_by_user_id text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: apikey; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.apikey (
    id text NOT NULL,
    config_id text DEFAULT 'default'::text NOT NULL,
    name text,
    start text,
    prefix text,
    key text NOT NULL,
    reference_id text NOT NULL,
    refill_interval integer,
    refill_amount integer,
    last_refill_at timestamp with time zone,
    enabled boolean DEFAULT true,
    rate_limit_enabled boolean DEFAULT true,
    rate_limit_time_window integer DEFAULT 60000,
    rate_limit_max integer DEFAULT 120,
    request_count integer DEFAULT 0,
    remaining integer,
    last_request timestamp with time zone,
    expires_at timestamp with time zone,
    created_at timestamp with time zone NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    permissions text,
    metadata text
);


--
-- Name: audit_issues; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audit_issues (
    id text NOT NULL,
    audit_id text NOT NULL,
    page_id text,
    page_url text NOT NULL,
    issue_type text NOT NULL,
    severity text DEFAULT 'info'::text NOT NULL,
    details_json text
);


--
-- Name: audit_lighthouse_results; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audit_lighthouse_results (
    id text NOT NULL,
    audit_id text NOT NULL,
    page_id text NOT NULL,
    strategy text NOT NULL,
    performance_score integer,
    accessibility_score integer,
    best_practices_score integer,
    seo_score integer,
    lcp_ms real,
    cls real,
    inp_ms real,
    ttfb_ms real,
    error_message text,
    r2_key text,
    payload_size_bytes integer
);


--
-- Name: audit_pages; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audit_pages (
    id text NOT NULL,
    audit_id text NOT NULL,
    url text NOT NULL,
    status_code integer,
    redirect_url text,
    title text,
    meta_description text,
    canonical_url text,
    robots_meta text,
    og_title text,
    og_description text,
    og_image text,
    h1_count integer DEFAULT 0 NOT NULL,
    h2_count integer DEFAULT 0 NOT NULL,
    h3_count integer DEFAULT 0 NOT NULL,
    h4_count integer DEFAULT 0 NOT NULL,
    h5_count integer DEFAULT 0 NOT NULL,
    h6_count integer DEFAULT 0 NOT NULL,
    word_count integer DEFAULT 0 NOT NULL,
    images_total integer DEFAULT 0 NOT NULL,
    images_missing_alt integer DEFAULT 0 NOT NULL,
    internal_link_count integer DEFAULT 0 NOT NULL,
    external_link_count integer DEFAULT 0 NOT NULL,
    has_structured_data boolean DEFAULT false NOT NULL,
    is_indexable boolean DEFAULT true NOT NULL,
    response_time_ms integer,
    x_robots_tag text,
    header_canonical_url text,
    crawl_depth integer,
    in_sitemap boolean DEFAULT false NOT NULL,
    content_hash text,
    fetch_class text DEFAULT 'ok'::text NOT NULL
);


--
-- Name: audit_schedules; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audit_schedules (
    project_id text NOT NULL,
    schedule_interval text DEFAULT 'manual'::text NOT NULL,
    next_run_at text,
    start_url text NOT NULL,
    scope text NOT NULL,
    max_pages integer DEFAULT 50 NOT NULL,
    exclude_paths text DEFAULT '[]'::text NOT NULL,
    render_java_script boolean DEFAULT false NOT NULL,
    lighthouse_strategy text DEFAULT 'none'::text NOT NULL,
    last_scheduled_run_at text,
    last_skip_reason text,
    retry_after text,
    revision integer DEFAULT 1 NOT NULL,
    created_at text NOT NULL,
    updated_at text NOT NULL
);


--
-- Name: audits; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.audits (
    id text NOT NULL,
    project_id text NOT NULL,
    started_by_user_id text NOT NULL,
    start_url text NOT NULL,
    status text DEFAULT 'running'::text NOT NULL,
    workflow_instance_id text,
    config text DEFAULT '{}'::text NOT NULL,
    pages_crawled integer DEFAULT 0 NOT NULL,
    pages_total integer DEFAULT 0 NOT NULL,
    lighthouse_total integer DEFAULT 0 NOT NULL,
    lighthouse_completed integer DEFAULT 0 NOT NULL,
    lighthouse_failed integer DEFAULT 0 NOT NULL,
    current_phase text DEFAULT 'discovery'::text,
    started_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    completed_at text,
    error_code text,
    error_detail text,
    failed_phase text,
    trigger text DEFAULT 'manual'::text NOT NULL,
    scheduled_for text
);


--
-- Name: backlink_snapshots; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.backlink_snapshots (
    id integer NOT NULL,
    project_id text NOT NULL,
    domain text NOT NULL,
    rank integer,
    backlinks bigint,
    referring_domains bigint,
    broken_backlinks bigint,
    new_backlinks bigint,
    lost_backlinks bigint,
    new_referring_domains bigint,
    lost_referring_domains bigint,
    captured_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: backlink_snapshots_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.backlink_snapshots_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: backlink_snapshots_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.backlink_snapshots_id_seq OWNED BY public.backlink_snapshots.id;


--
-- Name: billing_customer_status; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.billing_customer_status (
    organization_id text NOT NULL,
    is_paying boolean DEFAULT false NOT NULL,
    paid_plan_id text,
    paid_plan_status text,
    customer_json text NOT NULL,
    synced_at text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: crawler_credentials; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.crawler_credentials (
    id text NOT NULL,
    project_id text NOT NULL,
    host text NOT NULL,
    provider text NOT NULL,
    signature_input text NOT NULL,
    signature text NOT NULL,
    expires_at text,
    created_by_user_id text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: dashboard_step_dismissals; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.dashboard_step_dismissals (
    user_id text NOT NULL,
    project_id text NOT NULL,
    step text NOT NULL
);


--
-- Name: data_refresh_claims; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.data_refresh_claims (
    key text NOT NULL,
    organization_id text NOT NULL,
    token text NOT NULL,
    next_attempt_at bigint NOT NULL
);


--
-- Name: every_app_transfer_users; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.every_app_transfer_users (
    secret_hash text NOT NULL,
    previous_user_id text NOT NULL,
    user_id text NOT NULL
);


--
-- Name: every_app_transfers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.every_app_transfers (
    secret_hash text NOT NULL,
    created_by_user_id text NOT NULL,
    expires_at text NOT NULL,
    active_at text
);


--
-- Name: ga4_connections; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.ga4_connections (
    id text NOT NULL,
    project_id text NOT NULL,
    organization_id text NOT NULL,
    property_id text NOT NULL,
    property_display_name text NOT NULL,
    property_time_zone text NOT NULL,
    property_currency_code text NOT NULL,
    connected_by_user_id text NOT NULL,
    ga4_account_id text NOT NULL,
    connected_account_email text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: gsc_connections; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.gsc_connections (
    id text NOT NULL,
    project_id text NOT NULL,
    organization_id text NOT NULL,
    site_url text NOT NULL,
    connected_by_user_id text NOT NULL,
    connected_account_email text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    gsc_account_id text,
    platform text,
    platform_handle text
);


--
-- Name: guest_accounts; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.guest_accounts (
    user_id text NOT NULL,
    ip_hash text NOT NULL,
    claim_token text NOT NULL,
    created_at text NOT NULL,
    slot integer DEFAULT 0 NOT NULL,
    agent text,
    claimed_by_user_id text
);


--
-- Name: invitation; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.invitation (
    id text NOT NULL,
    organization_id text NOT NULL,
    email text NOT NULL,
    role text,
    status text DEFAULT 'pending'::text NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    inviter_id text NOT NULL
);


--
-- Name: invitation_projects; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.invitation_projects (
    invitation_id text NOT NULL,
    project_id text NOT NULL
);


--
-- Name: keyword_metrics; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.keyword_metrics (
    id integer NOT NULL,
    project_id text NOT NULL,
    keyword text NOT NULL,
    location_code integer NOT NULL,
    language_code text DEFAULT 'en'::text NOT NULL,
    search_volume integer,
    cpc real,
    competition real,
    keyword_difficulty integer,
    intent text,
    monthly_searches text,
    fetched_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: keyword_metrics_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.keyword_metrics_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: keyword_metrics_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.keyword_metrics_id_seq OWNED BY public.keyword_metrics.id;


--
-- Name: local_rank_businesses; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_businesses (
    id text NOT NULL,
    scan_id text NOT NULL,
    identity text NOT NULL,
    title text NOT NULL,
    cid text,
    place_id text,
    address text,
    rating double precision,
    reviews integer
);


--
-- Name: local_rank_checks; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_checks (
    id text NOT NULL,
    project_id text NOT NULL,
    tracker_id text NOT NULL,
    status text NOT NULL,
    error text,
    created_at text NOT NULL,
    completed_at text,
    trigger text DEFAULT 'manual'::text NOT NULL
);


--
-- Name: local_rank_keywords; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_keywords (
    id text NOT NULL,
    tracker_id text NOT NULL,
    keyword text NOT NULL,
    archived_at text
);


--
-- Name: local_rank_points; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_points (
    id text NOT NULL,
    scan_id text NOT NULL,
    "row" integer NOT NULL,
    col integer NOT NULL,
    latitude double precision NOT NULL,
    longitude double precision NOT NULL,
    status text NOT NULL,
    rank integer,
    results_count integer,
    error text,
    collected_at text
);


--
-- Name: local_rank_results; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_results (
    id text NOT NULL,
    point_id text NOT NULL,
    business_id text NOT NULL,
    rank integer NOT NULL
);


--
-- Name: local_rank_scans; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_scans (
    id text NOT NULL,
    check_id text NOT NULL,
    project_id text NOT NULL,
    tracker_id text NOT NULL,
    keyword_id text NOT NULL,
    status text NOT NULL,
    error text,
    created_at text NOT NULL,
    completed_at text
);


--
-- Name: local_rank_trackers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.local_rank_trackers (
    id text NOT NULL,
    project_id text NOT NULL,
    title text NOT NULL,
    address text,
    cid text,
    place_id text,
    latitude double precision NOT NULL,
    longitude double precision NOT NULL,
    grid_size integer NOT NULL,
    spacing_km double precision NOT NULL,
    language_code text NOT NULL,
    created_at text NOT NULL,
    schedule_interval text DEFAULT 'manual'::text NOT NULL,
    next_check_at text,
    last_skip_reason text
);


--
-- Name: member; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.member (
    id text NOT NULL,
    organization_id text NOT NULL,
    user_id text NOT NULL,
    role text DEFAULT 'member'::text NOT NULL,
    created_at timestamp with time zone NOT NULL
);


--
-- Name: member_projects; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.member_projects (
    member_id text NOT NULL,
    project_id text NOT NULL
);


--
-- Name: notification_reads; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.notification_reads (
    notification_id text NOT NULL,
    user_id text NOT NULL,
    read_at text NOT NULL
);


--
-- Name: notifications; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.notifications (
    id text NOT NULL,
    project_id text NOT NULL,
    kind text NOT NULL,
    created_at text NOT NULL,
    audit_id text,
    previous_audit_id text,
    issue_type text,
    affected_pages integer,
    connection_id text,
    end_date text,
    clicks integer,
    previous_clicks integer
);


--
-- Name: organization; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.organization (
    id text NOT NULL,
    name text NOT NULL,
    slug text NOT NULL,
    logo text,
    created_at timestamp with time zone NOT NULL,
    metadata text
);


--
-- Name: organization_activation_state; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.organization_activation_state (
    organization_id text NOT NULL,
    first_mcp_authorized_at text,
    first_mcp_tool_call_at text,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    trustpilot_invited_at text
);


--
-- Name: project_activation_state; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_activation_state (
    project_id text NOT NULL,
    competitor_step_clicked_at text,
    mcp_card_dismissed_at text,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    ga4_card_dismissed_at text,
    keyword_step_clicked_at text
);


--
-- Name: project_competitors; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_competitors (
    id text NOT NULL,
    project_id text NOT NULL,
    domain text NOT NULL,
    name text,
    notes text,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_by text NOT NULL
);


--
-- Name: project_context_sections; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_context_sections (
    project_id text NOT NULL,
    key text NOT NULL,
    title text,
    content text NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_by text NOT NULL
);


--
-- Name: project_embeds; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_embeds (
    project_id text NOT NULL,
    token text NOT NULL,
    created_by_user_id text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: project_key_pages; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_key_pages (
    id text NOT NULL,
    project_id text NOT NULL,
    url text NOT NULL,
    role text NOT NULL,
    topic text,
    notes text,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_by text NOT NULL
);


--
-- Name: project_research_log; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.project_research_log (
    id text NOT NULL,
    project_id text NOT NULL,
    entry_date text NOT NULL,
    summary text NOT NULL,
    created_by text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: projects; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.projects (
    id text NOT NULL,
    organization_id text NOT NULL,
    name text NOT NULL,
    domain text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    archived_at text,
    location_code integer DEFAULT 2840 NOT NULL,
    language_code text DEFAULT 'en'::text NOT NULL,
    ai_research_keywords text,
    indexnow_key text,
    brand_name text,
    analytics_provider text
);


--
-- Name: rank_check_runs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.rank_check_runs (
    id text NOT NULL,
    config_id text NOT NULL,
    project_id text NOT NULL,
    status text DEFAULT 'pending'::text NOT NULL,
    keywords_total integer DEFAULT 0 NOT NULL,
    keywords_checked integer DEFAULT 0 NOT NULL,
    is_subset_run boolean DEFAULT false NOT NULL,
    error_message text,
    started_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    completed_at text
);


--
-- Name: rank_snapshots; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.rank_snapshots (
    id integer NOT NULL,
    run_id text NOT NULL,
    tracking_keyword_id text NOT NULL,
    keyword text NOT NULL,
    device text NOT NULL,
    "position" integer,
    url text,
    serp_features text,
    checked_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: rank_snapshots_id_seq; Type: SEQUENCE; Schema: public; Owner: -
--

CREATE SEQUENCE public.rank_snapshots_id_seq
    AS integer
    START WITH 1
    INCREMENT BY 1
    NO MINVALUE
    NO MAXVALUE
    CACHE 1;


--
-- Name: rank_snapshots_id_seq; Type: SEQUENCE OWNED BY; Schema: public; Owner: -
--

ALTER SEQUENCE public.rank_snapshots_id_seq OWNED BY public.rank_snapshots.id;


--
-- Name: rank_tracking_configs; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.rank_tracking_configs (
    id text NOT NULL,
    project_id text NOT NULL,
    domain text NOT NULL,
    location_code integer DEFAULT 2840 NOT NULL,
    language_code text DEFAULT 'en'::text NOT NULL,
    devices text DEFAULT 'both'::text NOT NULL,
    serp_depth integer NOT NULL,
    schedule_interval text DEFAULT 'weekly'::text NOT NULL,
    is_active boolean DEFAULT true NOT NULL,
    last_checked_at text,
    next_check_at text,
    last_skip_reason text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    location_name text
);


--
-- Name: rank_tracking_keywords; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.rank_tracking_keywords (
    id text NOT NULL,
    config_id text NOT NULL,
    keyword text NOT NULL,
    search_volume integer,
    keyword_difficulty integer,
    cpc real,
    metrics_fetched_at text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    match_case boolean DEFAULT false NOT NULL,
    pinned_at text
);


--
-- Name: report_templates; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.report_templates (
    id text NOT NULL,
    project_id text NOT NULL,
    name text NOT NULL,
    description text NOT NULL,
    instructions text NOT NULL,
    created_by text NOT NULL,
    created_by_user_id text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: reports; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.reports (
    id text NOT NULL,
    project_id text NOT NULL,
    title text NOT NULL,
    summary text NOT NULL,
    html text NOT NULL,
    skill text,
    template_id text,
    created_by text NOT NULL,
    created_by_user_id text NOT NULL,
    size_bytes integer NOT NULL,
    share_token text,
    shared_at text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    skills_outdated boolean
);


--
-- Name: sam_sessions; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.sam_sessions (
    id text NOT NULL,
    project_id text NOT NULL,
    user_id text NOT NULL,
    title text DEFAULT 'New chat'::text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    archived_at text
);


--
-- Name: saved_keyword_tag_assignments; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.saved_keyword_tag_assignments (
    saved_keyword_id text NOT NULL,
    tag_id text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: saved_keyword_tags; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.saved_keyword_tags (
    id text NOT NULL,
    project_id text NOT NULL,
    name text NOT NULL,
    normalized_name text NOT NULL,
    color text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: saved_keywords; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.saved_keywords (
    id text NOT NULL,
    project_id text NOT NULL,
    keyword text NOT NULL,
    location_code integer DEFAULT 2840 NOT NULL,
    language_code text DEFAULT 'en'::text NOT NULL,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL
);


--
-- Name: search_notification_state; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.search_notification_state (
    connection_id text NOT NULL,
    end_date text NOT NULL,
    decline text NOT NULL,
    last_win text
);


--
-- Name: session; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.session (
    id text NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    token text NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone NOT NULL,
    ip_address text,
    user_agent text,
    user_id text NOT NULL,
    active_organization_id text
);


--
-- Name: stripe_projects_grant; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.stripe_projects_grant (
    id text NOT NULL,
    user_id text NOT NULL,
    organization_id text NOT NULL,
    stripe_account_id text NOT NULL,
    access_token_hash text NOT NULL,
    access_token_expires_at text NOT NULL,
    refresh_token_hash text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: stripe_projects_resource; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.stripe_projects_resource (
    id text NOT NULL,
    user_id text NOT NULL,
    organization_id text NOT NULL,
    stripe_account_id text NOT NULL,
    api_key_id text NOT NULL,
    created_at text NOT NULL
);


--
-- Name: telemetry_state; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.telemetry_state (
    id integer DEFAULT 1 NOT NULL,
    install_id text NOT NULL,
    last_heartbeat_at timestamp with time zone,
    last_version text,
    mcp_tool_call_count integer DEFAULT 0 NOT NULL,
    installed_at timestamp with time zone
);


--
-- Name: user; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public."user" (
    id text NOT NULL,
    name text NOT NULL,
    email text NOT NULL,
    email_verified boolean DEFAULT false NOT NULL,
    image text,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL,
    analytics_opted_out boolean,
    last_active_organization_id text,
    terms_accepted_version text,
    terms_accepted_at timestamp with time zone,
    product_updates_opt_in boolean,
    product_updates_changed_at timestamp with time zone,
    distance_unit text,
    currency text,
    last_project_id text
);


--
-- Name: user_onboarding_answers; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.user_onboarding_answers (
    user_id text NOT NULL,
    organization_id text NOT NULL,
    interested_features text DEFAULT '[]'::text NOT NULL,
    work_for text,
    client_website_count text,
    found_via text,
    mcp_setup_intent text,
    completed_at text,
    gsc_nudge_dismissed_at text,
    created_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    updated_at text DEFAULT to_char((now() AT TIME ZONE 'utc'::text), 'YYYY-MM-DD"T"HH24:MI:SS.MS"Z"'::text) NOT NULL,
    seo_wrapped_seen_at text,
    sidebar_notice_dismissed_at text
);


--
-- Name: user_signup_campaigns; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.user_signup_campaigns (
    user_id text NOT NULL,
    utm_source text,
    utm_campaign text,
    utm_content text,
    entry text,
    was_guest boolean,
    agent text,
    utm_medium text,
    landing_page text,
    last_page text,
    referrer_domain text,
    organization_id text
);


--
-- Name: verification; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.verification (
    id text NOT NULL,
    identifier text NOT NULL,
    value text NOT NULL,
    expires_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone DEFAULT now() NOT NULL,
    updated_at timestamp with time zone DEFAULT now() NOT NULL
);


--
-- Name: weekly_report_sends; Type: TABLE; Schema: public; Owner: -
--

CREATE TABLE public.weekly_report_sends (
    user_id text NOT NULL,
    week_start text NOT NULL,
    project_id text,
    status text NOT NULL,
    updated_at text NOT NULL
);


--
-- Name: backlink_snapshots id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.backlink_snapshots ALTER COLUMN id SET DEFAULT nextval('public.backlink_snapshots_id_seq'::regclass);


--
-- Name: keyword_metrics id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.keyword_metrics ALTER COLUMN id SET DEFAULT nextval('public.keyword_metrics_id_seq'::regclass);


--
-- Name: rank_snapshots id; Type: DEFAULT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_snapshots ALTER COLUMN id SET DEFAULT nextval('public.rank_snapshots_id_seq'::regclass);


--
-- Name: account_deletion_requests account_deletion_requests_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.account_deletion_requests
    ADD CONSTRAINT account_deletion_requests_pkey PRIMARY KEY (user_id);


--
-- Name: account account_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.account
    ADD CONSTRAINT account_pkey PRIMARY KEY (id);


--
-- Name: agent_threads agent_threads_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.agent_threads
    ADD CONSTRAINT agent_threads_pkey PRIMARY KEY (id);


--
-- Name: agent_turns agent_turns_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.agent_turns
    ADD CONSTRAINT agent_turns_pkey PRIMARY KEY (id);


--
-- Name: ai_matches ai_matches_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_matches
    ADD CONSTRAINT ai_matches_pkey PRIMARY KEY (id);


--
-- Name: ai_observations ai_observations_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_observations
    ADD CONSTRAINT ai_observations_pkey PRIMARY KEY (id);


--
-- Name: ai_prompts ai_prompts_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_prompts
    ADD CONSTRAINT ai_prompts_pkey PRIMARY KEY (id);


--
-- Name: ai_runs ai_runs_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_runs
    ADD CONSTRAINT ai_runs_pkey PRIMARY KEY (id);


--
-- Name: ai_sources ai_sources_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_sources
    ADD CONSTRAINT ai_sources_pkey PRIMARY KEY (id);


--
-- Name: ai_trackers ai_trackers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_trackers
    ADD CONSTRAINT ai_trackers_pkey PRIMARY KEY (id);


--
-- Name: analytics_key_connections analytics_key_connections_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.analytics_key_connections
    ADD CONSTRAINT analytics_key_connections_pkey PRIMARY KEY (id);


--
-- Name: apikey apikey_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.apikey
    ADD CONSTRAINT apikey_pkey PRIMARY KEY (id);


--
-- Name: audit_issues audit_issues_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_issues
    ADD CONSTRAINT audit_issues_pkey PRIMARY KEY (id);


--
-- Name: audit_lighthouse_results audit_lighthouse_results_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_lighthouse_results
    ADD CONSTRAINT audit_lighthouse_results_pkey PRIMARY KEY (id);


--
-- Name: audit_pages audit_pages_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_pages
    ADD CONSTRAINT audit_pages_pkey PRIMARY KEY (id);


--
-- Name: audit_schedules audit_schedules_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_schedules
    ADD CONSTRAINT audit_schedules_pkey PRIMARY KEY (project_id);


--
-- Name: audits audits_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audits
    ADD CONSTRAINT audits_pkey PRIMARY KEY (id);


--
-- Name: backlink_snapshots backlink_snapshots_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.backlink_snapshots
    ADD CONSTRAINT backlink_snapshots_pkey PRIMARY KEY (id);


--
-- Name: billing_customer_status billing_customer_status_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.billing_customer_status
    ADD CONSTRAINT billing_customer_status_pkey PRIMARY KEY (organization_id);


--
-- Name: crawler_credentials crawler_credentials_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.crawler_credentials
    ADD CONSTRAINT crawler_credentials_pkey PRIMARY KEY (id);


--
-- Name: dashboard_step_dismissals dashboard_step_dismissals_user_id_project_id_step_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.dashboard_step_dismissals
    ADD CONSTRAINT dashboard_step_dismissals_user_id_project_id_step_pk PRIMARY KEY (user_id, project_id, step);


--
-- Name: data_refresh_claims data_refresh_claims_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.data_refresh_claims
    ADD CONSTRAINT data_refresh_claims_pkey PRIMARY KEY (key);


--
-- Name: every_app_transfer_users every_app_transfer_users_secret_hash_previous_user_id_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.every_app_transfer_users
    ADD CONSTRAINT every_app_transfer_users_secret_hash_previous_user_id_pk PRIMARY KEY (secret_hash, previous_user_id);


--
-- Name: every_app_transfers every_app_transfers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.every_app_transfers
    ADD CONSTRAINT every_app_transfers_pkey PRIMARY KEY (secret_hash);


--
-- Name: ga4_connections ga4_connections_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ga4_connections
    ADD CONSTRAINT ga4_connections_pkey PRIMARY KEY (id);


--
-- Name: gsc_connections gsc_connections_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.gsc_connections
    ADD CONSTRAINT gsc_connections_pkey PRIMARY KEY (id);


--
-- Name: guest_accounts guest_accounts_claim_token_unique; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.guest_accounts
    ADD CONSTRAINT guest_accounts_claim_token_unique UNIQUE (claim_token);


--
-- Name: guest_accounts guest_accounts_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.guest_accounts
    ADD CONSTRAINT guest_accounts_pkey PRIMARY KEY (user_id);


--
-- Name: invitation invitation_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation
    ADD CONSTRAINT invitation_pkey PRIMARY KEY (id);


--
-- Name: invitation_projects invitation_projects_invitation_id_project_id_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation_projects
    ADD CONSTRAINT invitation_projects_invitation_id_project_id_pk PRIMARY KEY (invitation_id, project_id);


--
-- Name: keyword_metrics keyword_metrics_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.keyword_metrics
    ADD CONSTRAINT keyword_metrics_pkey PRIMARY KEY (id);


--
-- Name: local_rank_businesses local_rank_businesses_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_businesses
    ADD CONSTRAINT local_rank_businesses_pkey PRIMARY KEY (id);


--
-- Name: local_rank_checks local_rank_checks_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_checks
    ADD CONSTRAINT local_rank_checks_pkey PRIMARY KEY (id);


--
-- Name: local_rank_keywords local_rank_keywords_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_keywords
    ADD CONSTRAINT local_rank_keywords_pkey PRIMARY KEY (id);


--
-- Name: local_rank_points local_rank_points_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_points
    ADD CONSTRAINT local_rank_points_pkey PRIMARY KEY (id);


--
-- Name: local_rank_results local_rank_results_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_results
    ADD CONSTRAINT local_rank_results_pkey PRIMARY KEY (id);


--
-- Name: local_rank_scans local_rank_scans_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_scans
    ADD CONSTRAINT local_rank_scans_pkey PRIMARY KEY (id);


--
-- Name: local_rank_trackers local_rank_trackers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_trackers
    ADD CONSTRAINT local_rank_trackers_pkey PRIMARY KEY (id);


--
-- Name: member member_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member
    ADD CONSTRAINT member_pkey PRIMARY KEY (id);


--
-- Name: member_projects member_projects_member_id_project_id_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_projects
    ADD CONSTRAINT member_projects_member_id_project_id_pk PRIMARY KEY (member_id, project_id);


--
-- Name: notification_reads notification_reads_notification_id_user_id_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notification_reads
    ADD CONSTRAINT notification_reads_notification_id_user_id_pk PRIMARY KEY (notification_id, user_id);


--
-- Name: notifications notifications_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT notifications_pkey PRIMARY KEY (id);


--
-- Name: organization_activation_state organization_activation_state_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.organization_activation_state
    ADD CONSTRAINT organization_activation_state_pkey PRIMARY KEY (organization_id);


--
-- Name: organization organization_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.organization
    ADD CONSTRAINT organization_pkey PRIMARY KEY (id);


--
-- Name: organization organization_slug_unique; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.organization
    ADD CONSTRAINT organization_slug_unique UNIQUE (slug);


--
-- Name: project_activation_state project_activation_state_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_activation_state
    ADD CONSTRAINT project_activation_state_pkey PRIMARY KEY (project_id);


--
-- Name: project_competitors project_competitors_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_competitors
    ADD CONSTRAINT project_competitors_pkey PRIMARY KEY (id);


--
-- Name: project_context_sections project_context_sections_project_id_key_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_context_sections
    ADD CONSTRAINT project_context_sections_project_id_key_pk PRIMARY KEY (project_id, key);


--
-- Name: project_embeds project_embeds_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_embeds
    ADD CONSTRAINT project_embeds_pkey PRIMARY KEY (project_id);


--
-- Name: project_key_pages project_key_pages_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_key_pages
    ADD CONSTRAINT project_key_pages_pkey PRIMARY KEY (id);


--
-- Name: project_research_log project_research_log_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_research_log
    ADD CONSTRAINT project_research_log_pkey PRIMARY KEY (id);


--
-- Name: projects projects_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.projects
    ADD CONSTRAINT projects_pkey PRIMARY KEY (id);


--
-- Name: rank_check_runs rank_check_runs_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_check_runs
    ADD CONSTRAINT rank_check_runs_pkey PRIMARY KEY (id);


--
-- Name: rank_snapshots rank_snapshots_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_snapshots
    ADD CONSTRAINT rank_snapshots_pkey PRIMARY KEY (id);


--
-- Name: rank_tracking_configs rank_tracking_configs_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_tracking_configs
    ADD CONSTRAINT rank_tracking_configs_pkey PRIMARY KEY (id);


--
-- Name: rank_tracking_keywords rank_tracking_keywords_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_tracking_keywords
    ADD CONSTRAINT rank_tracking_keywords_pkey PRIMARY KEY (id);


--
-- Name: report_templates report_templates_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.report_templates
    ADD CONSTRAINT report_templates_pkey PRIMARY KEY (id);


--
-- Name: reports reports_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.reports
    ADD CONSTRAINT reports_pkey PRIMARY KEY (id);


--
-- Name: sam_sessions sam_sessions_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.sam_sessions
    ADD CONSTRAINT sam_sessions_pkey PRIMARY KEY (id);


--
-- Name: saved_keyword_tags saved_keyword_tags_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keyword_tags
    ADD CONSTRAINT saved_keyword_tags_pkey PRIMARY KEY (id);


--
-- Name: saved_keywords saved_keywords_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keywords
    ADD CONSTRAINT saved_keywords_pkey PRIMARY KEY (id);


--
-- Name: search_notification_state search_notification_state_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.search_notification_state
    ADD CONSTRAINT search_notification_state_pkey PRIMARY KEY (connection_id);


--
-- Name: session session_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.session
    ADD CONSTRAINT session_pkey PRIMARY KEY (id);


--
-- Name: session session_token_unique; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.session
    ADD CONSTRAINT session_token_unique UNIQUE (token);


--
-- Name: stripe_projects_grant stripe_projects_grant_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_grant
    ADD CONSTRAINT stripe_projects_grant_pkey PRIMARY KEY (id);


--
-- Name: stripe_projects_resource stripe_projects_resource_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_resource
    ADD CONSTRAINT stripe_projects_resource_pkey PRIMARY KEY (id);


--
-- Name: telemetry_state telemetry_state_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.telemetry_state
    ADD CONSTRAINT telemetry_state_pkey PRIMARY KEY (id);


--
-- Name: user user_email_unique; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."user"
    ADD CONSTRAINT user_email_unique UNIQUE (email);


--
-- Name: user_onboarding_answers user_onboarding_answers_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_onboarding_answers
    ADD CONSTRAINT user_onboarding_answers_pkey PRIMARY KEY (user_id);


--
-- Name: user user_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public."user"
    ADD CONSTRAINT user_pkey PRIMARY KEY (id);


--
-- Name: user_signup_campaigns user_signup_campaigns_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_signup_campaigns
    ADD CONSTRAINT user_signup_campaigns_pkey PRIMARY KEY (user_id);


--
-- Name: verification verification_pkey; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.verification
    ADD CONSTRAINT verification_pkey PRIMARY KEY (id);


--
-- Name: weekly_report_sends weekly_report_sends_user_id_week_start_pk; Type: CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.weekly_report_sends
    ADD CONSTRAINT weekly_report_sends_user_id_week_start_pk PRIMARY KEY (user_id, week_start);


--
-- Name: account_accountId_providerId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "account_accountId_providerId_idx" ON public.account USING btree (account_id, provider_id);


--
-- Name: account_deletion_requests_delete_after_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX account_deletion_requests_delete_after_idx ON public.account_deletion_requests USING btree (delete_after);


--
-- Name: account_google_grant_owner_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX account_google_grant_owner_idx ON public.account USING btree (user_id, provider_id, account_id) WHERE (provider_id = ANY (ARRAY['google-search-console'::text, 'google-analytics'::text]));


--
-- Name: account_userId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "account_userId_idx" ON public.account USING btree (user_id);


--
-- Name: agent_threads_owner_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX agent_threads_owner_idx ON public.agent_threads USING btree (project_id, user_id);


--
-- Name: agent_turns_position_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX agent_turns_position_idx ON public.agent_turns USING btree (thread_id, "position");


--
-- Name: ai_matches_observation_domain_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ai_matches_observation_domain_idx ON public.ai_matches USING btree (observation_id, domain);


--
-- Name: ai_observations_prompt_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ai_observations_prompt_idx ON public.ai_observations USING btree (prompt_id);


--
-- Name: ai_observations_run_prompt_engine_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ai_observations_run_prompt_engine_idx ON public.ai_observations USING btree (run_id, prompt_id, engine);


--
-- Name: ai_prompts_tracker_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ai_prompts_tracker_idx ON public.ai_prompts USING btree (tracker_id);


--
-- Name: ai_runs_one_active_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ai_runs_one_active_idx ON public.ai_runs USING btree (tracker_id) WHERE (status = ANY (ARRAY['queued'::text, 'running'::text]));


--
-- Name: ai_runs_project_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ai_runs_project_created_idx ON public.ai_runs USING btree (project_id, created_at);


--
-- Name: ai_sources_observation_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ai_sources_observation_idx ON public.ai_sources USING btree (observation_id);


--
-- Name: ai_trackers_due_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ai_trackers_due_idx ON public.ai_trackers USING btree (enabled, next_check_at);


--
-- Name: ai_trackers_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ai_trackers_project_idx ON public.ai_trackers USING btree (project_id);


--
-- Name: analytics_key_connections_organization_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX analytics_key_connections_organization_idx ON public.analytics_key_connections USING btree (organization_id);


--
-- Name: analytics_key_connections_project_provider_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX analytics_key_connections_project_provider_idx ON public.analytics_key_connections USING btree (project_id, provider);


--
-- Name: apikey_configId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "apikey_configId_idx" ON public.apikey USING btree (config_id);


--
-- Name: apikey_key_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX apikey_key_idx ON public.apikey USING btree (key);


--
-- Name: apikey_referenceId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "apikey_referenceId_idx" ON public.apikey USING btree (reference_id);


--
-- Name: audit_issues_audit_type_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_issues_audit_type_idx ON public.audit_issues USING btree (audit_id, issue_type);


--
-- Name: audit_issues_page_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_issues_page_id_idx ON public.audit_issues USING btree (page_id);


--
-- Name: audit_lighthouse_results_audit_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_lighthouse_results_audit_id_idx ON public.audit_lighthouse_results USING btree (audit_id);


--
-- Name: audit_lighthouse_results_page_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_lighthouse_results_page_id_idx ON public.audit_lighthouse_results USING btree (page_id);


--
-- Name: audit_pages_audit_url_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_pages_audit_url_idx ON public.audit_pages USING btree (audit_id, url);


--
-- Name: audit_schedules_due_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audit_schedules_due_idx ON public.audit_schedules USING btree (next_run_at, project_id);


--
-- Name: audits_project_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audits_project_id_idx ON public.audits USING btree (project_id);


--
-- Name: audits_running_scheduled_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX audits_running_scheduled_idx ON public.audits USING btree (project_id) WHERE ((trigger = 'scheduled'::text) AND (status = 'running'::text));


--
-- Name: audits_scheduled_slot_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX audits_scheduled_slot_idx ON public.audits USING btree (project_id, scheduled_for) WHERE (scheduled_for IS NOT NULL);


--
-- Name: audits_started_by_user_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX audits_started_by_user_id_idx ON public.audits USING btree (started_by_user_id);


--
-- Name: backlink_snapshots_project_captured_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX backlink_snapshots_project_captured_idx ON public.backlink_snapshots USING btree (project_id, captured_at);


--
-- Name: crawler_credentials_project_host_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX crawler_credentials_project_host_idx ON public.crawler_credentials USING btree (project_id, host);


--
-- Name: dashboard_step_dismissals_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX dashboard_step_dismissals_project_idx ON public.dashboard_step_dismissals USING btree (project_id);


--
-- Name: ga4_connections_connector_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ga4_connections_connector_idx ON public.ga4_connections USING btree (connected_by_user_id, ga4_account_id);


--
-- Name: ga4_connections_organization_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX ga4_connections_organization_idx ON public.ga4_connections USING btree (organization_id);


--
-- Name: ga4_connections_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX ga4_connections_project_idx ON public.ga4_connections USING btree (project_id);


--
-- Name: gsc_connections_organization_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX gsc_connections_organization_idx ON public.gsc_connections USING btree (organization_id);


--
-- Name: gsc_connections_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX gsc_connections_project_idx ON public.gsc_connections USING btree (project_id);


--
-- Name: guest_accounts_ip_hash_slot_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX guest_accounts_ip_hash_slot_idx ON public.guest_accounts USING btree (ip_hash, slot);


--
-- Name: invitation_email_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX invitation_email_idx ON public.invitation USING btree (email);


--
-- Name: invitation_organizationId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "invitation_organizationId_idx" ON public.invitation USING btree (organization_id);


--
-- Name: invitation_projects_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX invitation_projects_project_idx ON public.invitation_projects USING btree (project_id);


--
-- Name: keyword_metrics_lookup_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX keyword_metrics_lookup_idx ON public.keyword_metrics USING btree (project_id, keyword, location_code, language_code, fetched_at);


--
-- Name: keyword_metrics_unique_project_keyword_location_language; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX keyword_metrics_unique_project_keyword_location_language ON public.keyword_metrics USING btree (project_id, keyword, location_code, language_code);


--
-- Name: local_rank_businesses_scan_identity_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_businesses_scan_identity_idx ON public.local_rank_businesses USING btree (scan_id, identity);


--
-- Name: local_rank_checks_one_active_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_checks_one_active_idx ON public.local_rank_checks USING btree (tracker_id) WHERE (status = ANY (ARRAY['queued'::text, 'running'::text]));


--
-- Name: local_rank_checks_tracker_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_checks_tracker_created_idx ON public.local_rank_checks USING btree (tracker_id, created_at);


--
-- Name: local_rank_keywords_tracker_keyword_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_keywords_tracker_keyword_idx ON public.local_rank_keywords USING btree (tracker_id, keyword);


--
-- Name: local_rank_points_scan_position_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_points_scan_position_idx ON public.local_rank_points USING btree (scan_id, "row", col);


--
-- Name: local_rank_results_business_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_results_business_idx ON public.local_rank_results USING btree (business_id);


--
-- Name: local_rank_results_point_business_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_results_point_business_idx ON public.local_rank_results USING btree (point_id, business_id);


--
-- Name: local_rank_scans_check_keyword_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX local_rank_scans_check_keyword_idx ON public.local_rank_scans USING btree (check_id, keyword_id);


--
-- Name: local_rank_scans_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_scans_project_idx ON public.local_rank_scans USING btree (project_id);


--
-- Name: local_rank_scans_tracker_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_scans_tracker_created_idx ON public.local_rank_scans USING btree (tracker_id, created_at);


--
-- Name: local_rank_trackers_due_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_trackers_due_idx ON public.local_rank_trackers USING btree (schedule_interval, next_check_at);


--
-- Name: local_rank_trackers_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX local_rank_trackers_project_idx ON public.local_rank_trackers USING btree (project_id);


--
-- Name: member_organizationId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "member_organizationId_idx" ON public.member USING btree (organization_id);


--
-- Name: member_organizationId_userId_uidx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX "member_organizationId_userId_uidx" ON public.member USING btree (organization_id, user_id);


--
-- Name: member_projects_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX member_projects_project_idx ON public.member_projects USING btree (project_id);


--
-- Name: member_userId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "member_userId_idx" ON public.member USING btree (user_id);


--
-- Name: notification_reads_user_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX notification_reads_user_idx ON public.notification_reads USING btree (user_id);


--
-- Name: notifications_audit_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX notifications_audit_idx ON public.notifications USING btree (audit_id);


--
-- Name: notifications_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX notifications_created_idx ON public.notifications USING btree (created_at, id);


--
-- Name: notifications_previous_audit_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX notifications_previous_audit_idx ON public.notifications USING btree (previous_audit_id);


--
-- Name: notifications_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX notifications_project_idx ON public.notifications USING btree (project_id, created_at, id);


--
-- Name: notifications_search_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX notifications_search_idx ON public.notifications USING btree (connection_id, end_date);


--
-- Name: organization_slug_uidx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX organization_slug_uidx ON public.organization USING btree (slug);


--
-- Name: project_competitors_project_domain_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX project_competitors_project_domain_idx ON public.project_competitors USING btree (project_id, domain);


--
-- Name: project_embeds_token_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX project_embeds_token_idx ON public.project_embeds USING btree (token);


--
-- Name: project_key_pages_project_url_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX project_key_pages_project_url_idx ON public.project_key_pages USING btree (project_id, url);


--
-- Name: project_research_log_project_date_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX project_research_log_project_date_idx ON public.project_research_log USING btree (project_id, entry_date);


--
-- Name: projects_one_default_per_organization_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX projects_one_default_per_organization_idx ON public.projects USING btree (organization_id) WHERE ((name = 'Default'::text) AND (domain IS NULL) AND (archived_at IS NULL));


--
-- Name: projects_organization_id_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX projects_organization_id_idx ON public.projects USING btree (organization_id);


--
-- Name: rank_check_runs_config_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX rank_check_runs_config_idx ON public.rank_check_runs USING btree (config_id, started_at);


--
-- Name: rank_check_runs_one_active_per_config_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX rank_check_runs_one_active_per_config_idx ON public.rank_check_runs USING btree (config_id) WHERE (status = ANY (ARRAY['pending'::text, 'running'::text]));


--
-- Name: rank_check_runs_project_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX rank_check_runs_project_idx ON public.rank_check_runs USING btree (project_id, started_at);


--
-- Name: rank_snapshots_keyword_device_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX rank_snapshots_keyword_device_idx ON public.rank_snapshots USING btree (tracking_keyword_id, device, checked_at);


--
-- Name: rank_snapshots_run_keyword_device_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX rank_snapshots_run_keyword_device_idx ON public.rank_snapshots USING btree (run_id, tracking_keyword_id, device);


--
-- Name: rank_tracking_configs_local_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX rank_tracking_configs_local_idx ON public.rank_tracking_configs USING btree (project_id, domain, location_code, language_code, location_name) WHERE (location_name IS NOT NULL);


--
-- Name: rank_tracking_configs_national_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX rank_tracking_configs_national_idx ON public.rank_tracking_configs USING btree (project_id, domain, location_code, language_code) WHERE (location_name IS NULL);


--
-- Name: rank_tracking_configs_project_active_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX rank_tracking_configs_project_active_created_idx ON public.rank_tracking_configs USING btree (project_id, is_active, created_at);


--
-- Name: rank_tracking_keywords_config_keyword_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX rank_tracking_keywords_config_keyword_idx ON public.rank_tracking_keywords USING btree (config_id, keyword);


--
-- Name: report_templates_project_name_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX report_templates_project_name_idx ON public.report_templates USING btree (project_id, name);


--
-- Name: reports_project_updated_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX reports_project_updated_idx ON public.reports USING btree (project_id, updated_at, id, size_bytes);


--
-- Name: reports_share_token_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX reports_share_token_idx ON public.reports USING btree (share_token);


--
-- Name: sam_sessions_project_updated_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX sam_sessions_project_updated_idx ON public.sam_sessions USING btree (project_id, updated_at);


--
-- Name: saved_keyword_tag_assignments_tag_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX saved_keyword_tag_assignments_tag_idx ON public.saved_keyword_tag_assignments USING btree (tag_id);


--
-- Name: saved_keyword_tag_assignments_unique_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX saved_keyword_tag_assignments_unique_idx ON public.saved_keyword_tag_assignments USING btree (saved_keyword_id, tag_id);


--
-- Name: saved_keyword_tags_project_name_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX saved_keyword_tags_project_name_idx ON public.saved_keyword_tags USING btree (project_id, name);


--
-- Name: saved_keyword_tags_project_normalized_name_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX saved_keyword_tags_project_normalized_name_idx ON public.saved_keyword_tags USING btree (project_id, normalized_name);


--
-- Name: saved_keywords_project_created_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX saved_keywords_project_created_idx ON public.saved_keywords USING btree (project_id, created_at);


--
-- Name: saved_keywords_unique_project_keyword_location_language; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX saved_keywords_unique_project_keyword_location_language ON public.saved_keywords USING btree (project_id, keyword, location_code, language_code);


--
-- Name: session_updatedAt_userId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "session_updatedAt_userId_idx" ON public.session USING btree (updated_at, user_id);


--
-- Name: session_userId_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "session_userId_idx" ON public.session USING btree (user_id);


--
-- Name: stripe_projects_grant_access_token_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX stripe_projects_grant_access_token_idx ON public.stripe_projects_grant USING btree (access_token_hash);


--
-- Name: stripe_projects_grant_refresh_token_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE UNIQUE INDEX stripe_projects_grant_refresh_token_idx ON public.stripe_projects_grant USING btree (refresh_token_hash);


--
-- Name: stripe_projects_grant_user_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX stripe_projects_grant_user_idx ON public.stripe_projects_grant USING btree (user_id);


--
-- Name: stripe_projects_resource_user_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX stripe_projects_resource_user_idx ON public.stripe_projects_resource USING btree (user_id);


--
-- Name: user_onboarding_answers_organization_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX user_onboarding_answers_organization_idx ON public.user_onboarding_answers USING btree (organization_id);


--
-- Name: verification_expiresAt_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX "verification_expiresAt_idx" ON public.verification USING btree (expires_at);


--
-- Name: verification_identifier_idx; Type: INDEX; Schema: public; Owner: -
--

CREATE INDEX verification_identifier_idx ON public.verification USING btree (identifier);


--
-- Name: account_deletion_requests account_deletion_requests_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.account_deletion_requests
    ADD CONSTRAINT account_deletion_requests_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: account account_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.account
    ADD CONSTRAINT account_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: agent_threads agent_threads_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.agent_threads
    ADD CONSTRAINT agent_threads_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: agent_threads agent_threads_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.agent_threads
    ADD CONSTRAINT agent_threads_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: agent_turns agent_turns_thread_id_agent_threads_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.agent_turns
    ADD CONSTRAINT agent_turns_thread_id_agent_threads_id_fk FOREIGN KEY (thread_id) REFERENCES public.agent_threads(id) ON DELETE CASCADE;


--
-- Name: ai_matches ai_matches_observation_id_ai_observations_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_matches
    ADD CONSTRAINT ai_matches_observation_id_ai_observations_id_fk FOREIGN KEY (observation_id) REFERENCES public.ai_observations(id) ON DELETE CASCADE;


--
-- Name: ai_observations ai_observations_prompt_id_ai_prompts_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_observations
    ADD CONSTRAINT ai_observations_prompt_id_ai_prompts_id_fk FOREIGN KEY (prompt_id) REFERENCES public.ai_prompts(id) ON DELETE CASCADE;


--
-- Name: ai_observations ai_observations_run_id_ai_runs_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_observations
    ADD CONSTRAINT ai_observations_run_id_ai_runs_id_fk FOREIGN KEY (run_id) REFERENCES public.ai_runs(id) ON DELETE CASCADE;


--
-- Name: ai_prompts ai_prompts_tracker_id_ai_trackers_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_prompts
    ADD CONSTRAINT ai_prompts_tracker_id_ai_trackers_id_fk FOREIGN KEY (tracker_id) REFERENCES public.ai_trackers(id) ON DELETE CASCADE;


--
-- Name: ai_runs ai_runs_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_runs
    ADD CONSTRAINT ai_runs_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: ai_runs ai_runs_tracker_id_ai_trackers_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_runs
    ADD CONSTRAINT ai_runs_tracker_id_ai_trackers_id_fk FOREIGN KEY (tracker_id) REFERENCES public.ai_trackers(id) ON DELETE CASCADE;


--
-- Name: ai_sources ai_sources_observation_id_ai_observations_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_sources
    ADD CONSTRAINT ai_sources_observation_id_ai_observations_id_fk FOREIGN KEY (observation_id) REFERENCES public.ai_observations(id) ON DELETE CASCADE;


--
-- Name: ai_trackers ai_trackers_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ai_trackers
    ADD CONSTRAINT ai_trackers_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: analytics_key_connections analytics_key_connections_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.analytics_key_connections
    ADD CONSTRAINT analytics_key_connections_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: analytics_key_connections analytics_key_connections_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.analytics_key_connections
    ADD CONSTRAINT analytics_key_connections_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: audit_issues audit_issues_audit_id_audits_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_issues
    ADD CONSTRAINT audit_issues_audit_id_audits_id_fk FOREIGN KEY (audit_id) REFERENCES public.audits(id) ON DELETE CASCADE;


--
-- Name: audit_issues audit_issues_page_id_audit_pages_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_issues
    ADD CONSTRAINT audit_issues_page_id_audit_pages_id_fk FOREIGN KEY (page_id) REFERENCES public.audit_pages(id) ON DELETE CASCADE;


--
-- Name: audit_lighthouse_results audit_lighthouse_results_audit_id_audits_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_lighthouse_results
    ADD CONSTRAINT audit_lighthouse_results_audit_id_audits_id_fk FOREIGN KEY (audit_id) REFERENCES public.audits(id) ON DELETE CASCADE;


--
-- Name: audit_lighthouse_results audit_lighthouse_results_page_id_audit_pages_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_lighthouse_results
    ADD CONSTRAINT audit_lighthouse_results_page_id_audit_pages_id_fk FOREIGN KEY (page_id) REFERENCES public.audit_pages(id) ON DELETE CASCADE;


--
-- Name: audit_pages audit_pages_audit_id_audits_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_pages
    ADD CONSTRAINT audit_pages_audit_id_audits_id_fk FOREIGN KEY (audit_id) REFERENCES public.audits(id) ON DELETE CASCADE;


--
-- Name: audit_schedules audit_schedules_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audit_schedules
    ADD CONSTRAINT audit_schedules_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: audits audits_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.audits
    ADD CONSTRAINT audits_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: backlink_snapshots backlink_snapshots_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.backlink_snapshots
    ADD CONSTRAINT backlink_snapshots_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: billing_customer_status billing_customer_status_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.billing_customer_status
    ADD CONSTRAINT billing_customer_status_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: crawler_credentials crawler_credentials_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.crawler_credentials
    ADD CONSTRAINT crawler_credentials_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: dashboard_step_dismissals dashboard_step_dismissals_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.dashboard_step_dismissals
    ADD CONSTRAINT dashboard_step_dismissals_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: dashboard_step_dismissals dashboard_step_dismissals_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.dashboard_step_dismissals
    ADD CONSTRAINT dashboard_step_dismissals_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: data_refresh_claims data_refresh_claims_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.data_refresh_claims
    ADD CONSTRAINT data_refresh_claims_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: every_app_transfer_users every_app_transfer_users_secret_hash_every_app_transfers_secret; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.every_app_transfer_users
    ADD CONSTRAINT every_app_transfer_users_secret_hash_every_app_transfers_secret FOREIGN KEY (secret_hash) REFERENCES public.every_app_transfers(secret_hash) ON DELETE CASCADE;


--
-- Name: every_app_transfer_users every_app_transfer_users_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.every_app_transfer_users
    ADD CONSTRAINT every_app_transfer_users_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: every_app_transfers every_app_transfers_created_by_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.every_app_transfers
    ADD CONSTRAINT every_app_transfers_created_by_user_id_user_id_fk FOREIGN KEY (created_by_user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: ga4_connections ga4_connections_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ga4_connections
    ADD CONSTRAINT ga4_connections_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: ga4_connections ga4_connections_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.ga4_connections
    ADD CONSTRAINT ga4_connections_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: gsc_connections gsc_connections_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.gsc_connections
    ADD CONSTRAINT gsc_connections_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: gsc_connections gsc_connections_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.gsc_connections
    ADD CONSTRAINT gsc_connections_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: guest_accounts guest_accounts_claimed_by_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.guest_accounts
    ADD CONSTRAINT guest_accounts_claimed_by_user_id_user_id_fk FOREIGN KEY (claimed_by_user_id) REFERENCES public."user"(id) ON DELETE SET NULL;


--
-- Name: invitation invitation_inviter_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation
    ADD CONSTRAINT invitation_inviter_id_user_id_fk FOREIGN KEY (inviter_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: invitation invitation_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation
    ADD CONSTRAINT invitation_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: invitation_projects invitation_projects_invitation_id_invitation_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation_projects
    ADD CONSTRAINT invitation_projects_invitation_id_invitation_id_fk FOREIGN KEY (invitation_id) REFERENCES public.invitation(id) ON DELETE CASCADE;


--
-- Name: invitation_projects invitation_projects_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.invitation_projects
    ADD CONSTRAINT invitation_projects_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: keyword_metrics keyword_metrics_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.keyword_metrics
    ADD CONSTRAINT keyword_metrics_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: local_rank_businesses local_rank_businesses_scan_id_local_rank_scans_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_businesses
    ADD CONSTRAINT local_rank_businesses_scan_id_local_rank_scans_id_fk FOREIGN KEY (scan_id) REFERENCES public.local_rank_scans(id) ON DELETE CASCADE;


--
-- Name: local_rank_checks local_rank_checks_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_checks
    ADD CONSTRAINT local_rank_checks_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: local_rank_checks local_rank_checks_tracker_id_local_rank_trackers_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_checks
    ADD CONSTRAINT local_rank_checks_tracker_id_local_rank_trackers_id_fk FOREIGN KEY (tracker_id) REFERENCES public.local_rank_trackers(id) ON DELETE CASCADE;


--
-- Name: local_rank_keywords local_rank_keywords_tracker_id_local_rank_trackers_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_keywords
    ADD CONSTRAINT local_rank_keywords_tracker_id_local_rank_trackers_id_fk FOREIGN KEY (tracker_id) REFERENCES public.local_rank_trackers(id) ON DELETE CASCADE;


--
-- Name: local_rank_points local_rank_points_scan_id_local_rank_scans_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_points
    ADD CONSTRAINT local_rank_points_scan_id_local_rank_scans_id_fk FOREIGN KEY (scan_id) REFERENCES public.local_rank_scans(id) ON DELETE CASCADE;


--
-- Name: local_rank_results local_rank_results_business_id_local_rank_businesses_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_results
    ADD CONSTRAINT local_rank_results_business_id_local_rank_businesses_id_fk FOREIGN KEY (business_id) REFERENCES public.local_rank_businesses(id) ON DELETE CASCADE;


--
-- Name: local_rank_results local_rank_results_point_id_local_rank_points_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_results
    ADD CONSTRAINT local_rank_results_point_id_local_rank_points_id_fk FOREIGN KEY (point_id) REFERENCES public.local_rank_points(id) ON DELETE CASCADE;


--
-- Name: local_rank_scans local_rank_scans_check_id_local_rank_checks_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_scans
    ADD CONSTRAINT local_rank_scans_check_id_local_rank_checks_id_fk FOREIGN KEY (check_id) REFERENCES public.local_rank_checks(id) ON DELETE CASCADE;


--
-- Name: local_rank_scans local_rank_scans_keyword_id_local_rank_keywords_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_scans
    ADD CONSTRAINT local_rank_scans_keyword_id_local_rank_keywords_id_fk FOREIGN KEY (keyword_id) REFERENCES public.local_rank_keywords(id) ON DELETE CASCADE;


--
-- Name: local_rank_scans local_rank_scans_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_scans
    ADD CONSTRAINT local_rank_scans_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: local_rank_scans local_rank_scans_tracker_id_local_rank_trackers_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_scans
    ADD CONSTRAINT local_rank_scans_tracker_id_local_rank_trackers_id_fk FOREIGN KEY (tracker_id) REFERENCES public.local_rank_trackers(id) ON DELETE CASCADE;


--
-- Name: local_rank_trackers local_rank_trackers_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.local_rank_trackers
    ADD CONSTRAINT local_rank_trackers_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: member member_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member
    ADD CONSTRAINT member_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: member_projects member_projects_member_id_member_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_projects
    ADD CONSTRAINT member_projects_member_id_member_id_fk FOREIGN KEY (member_id) REFERENCES public.member(id) ON DELETE CASCADE;


--
-- Name: member_projects member_projects_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member_projects
    ADD CONSTRAINT member_projects_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: member member_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.member
    ADD CONSTRAINT member_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: notification_reads notification_reads_notification_id_notifications_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notification_reads
    ADD CONSTRAINT notification_reads_notification_id_notifications_id_fk FOREIGN KEY (notification_id) REFERENCES public.notifications(id) ON DELETE CASCADE;


--
-- Name: notification_reads notification_reads_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notification_reads
    ADD CONSTRAINT notification_reads_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: notifications notifications_audit_id_audits_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT notifications_audit_id_audits_id_fk FOREIGN KEY (audit_id) REFERENCES public.audits(id) ON DELETE CASCADE;


--
-- Name: notifications notifications_connection_id_gsc_connections_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT notifications_connection_id_gsc_connections_id_fk FOREIGN KEY (connection_id) REFERENCES public.gsc_connections(id) ON DELETE CASCADE;


--
-- Name: notifications notifications_previous_audit_id_audits_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT notifications_previous_audit_id_audits_id_fk FOREIGN KEY (previous_audit_id) REFERENCES public.audits(id) ON DELETE CASCADE;


--
-- Name: notifications notifications_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.notifications
    ADD CONSTRAINT notifications_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: organization_activation_state organization_activation_state_organization_id_organization_id_f; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.organization_activation_state
    ADD CONSTRAINT organization_activation_state_organization_id_organization_id_f FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: project_activation_state project_activation_state_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_activation_state
    ADD CONSTRAINT project_activation_state_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: project_competitors project_competitors_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_competitors
    ADD CONSTRAINT project_competitors_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: project_context_sections project_context_sections_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_context_sections
    ADD CONSTRAINT project_context_sections_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: project_embeds project_embeds_created_by_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_embeds
    ADD CONSTRAINT project_embeds_created_by_user_id_user_id_fk FOREIGN KEY (created_by_user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: project_embeds project_embeds_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_embeds
    ADD CONSTRAINT project_embeds_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: project_key_pages project_key_pages_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_key_pages
    ADD CONSTRAINT project_key_pages_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: project_research_log project_research_log_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.project_research_log
    ADD CONSTRAINT project_research_log_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: projects projects_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.projects
    ADD CONSTRAINT projects_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: rank_check_runs rank_check_runs_config_id_rank_tracking_configs_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_check_runs
    ADD CONSTRAINT rank_check_runs_config_id_rank_tracking_configs_id_fk FOREIGN KEY (config_id) REFERENCES public.rank_tracking_configs(id) ON DELETE CASCADE;


--
-- Name: rank_check_runs rank_check_runs_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_check_runs
    ADD CONSTRAINT rank_check_runs_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: rank_snapshots rank_snapshots_run_id_rank_check_runs_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_snapshots
    ADD CONSTRAINT rank_snapshots_run_id_rank_check_runs_id_fk FOREIGN KEY (run_id) REFERENCES public.rank_check_runs(id) ON DELETE CASCADE;


--
-- Name: rank_tracking_configs rank_tracking_configs_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_tracking_configs
    ADD CONSTRAINT rank_tracking_configs_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: rank_tracking_keywords rank_tracking_keywords_config_id_rank_tracking_configs_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.rank_tracking_keywords
    ADD CONSTRAINT rank_tracking_keywords_config_id_rank_tracking_configs_id_fk FOREIGN KEY (config_id) REFERENCES public.rank_tracking_configs(id) ON DELETE CASCADE;


--
-- Name: report_templates report_templates_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.report_templates
    ADD CONSTRAINT report_templates_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: reports reports_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.reports
    ADD CONSTRAINT reports_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: sam_sessions sam_sessions_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.sam_sessions
    ADD CONSTRAINT sam_sessions_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: sam_sessions sam_sessions_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.sam_sessions
    ADD CONSTRAINT sam_sessions_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: saved_keyword_tag_assignments saved_keyword_tag_assignments_saved_keyword_id_saved_keywords_i; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keyword_tag_assignments
    ADD CONSTRAINT saved_keyword_tag_assignments_saved_keyword_id_saved_keywords_i FOREIGN KEY (saved_keyword_id) REFERENCES public.saved_keywords(id) ON DELETE CASCADE;


--
-- Name: saved_keyword_tag_assignments saved_keyword_tag_assignments_tag_id_saved_keyword_tags_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keyword_tag_assignments
    ADD CONSTRAINT saved_keyword_tag_assignments_tag_id_saved_keyword_tags_id_fk FOREIGN KEY (tag_id) REFERENCES public.saved_keyword_tags(id) ON DELETE CASCADE;


--
-- Name: saved_keyword_tags saved_keyword_tags_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keyword_tags
    ADD CONSTRAINT saved_keyword_tags_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: saved_keywords saved_keywords_project_id_projects_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.saved_keywords
    ADD CONSTRAINT saved_keywords_project_id_projects_id_fk FOREIGN KEY (project_id) REFERENCES public.projects(id) ON DELETE CASCADE;


--
-- Name: search_notification_state search_notification_state_connection_id_gsc_connections_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.search_notification_state
    ADD CONSTRAINT search_notification_state_connection_id_gsc_connections_id_fk FOREIGN KEY (connection_id) REFERENCES public.gsc_connections(id) ON DELETE CASCADE;


--
-- Name: session session_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.session
    ADD CONSTRAINT session_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: stripe_projects_grant stripe_projects_grant_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_grant
    ADD CONSTRAINT stripe_projects_grant_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: stripe_projects_grant stripe_projects_grant_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_grant
    ADD CONSTRAINT stripe_projects_grant_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: stripe_projects_resource stripe_projects_resource_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_resource
    ADD CONSTRAINT stripe_projects_resource_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: stripe_projects_resource stripe_projects_resource_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.stripe_projects_resource
    ADD CONSTRAINT stripe_projects_resource_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: user_onboarding_answers user_onboarding_answers_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_onboarding_answers
    ADD CONSTRAINT user_onboarding_answers_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE CASCADE;


--
-- Name: user_onboarding_answers user_onboarding_answers_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_onboarding_answers
    ADD CONSTRAINT user_onboarding_answers_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: user_signup_campaigns user_signup_campaigns_organization_id_organization_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_signup_campaigns
    ADD CONSTRAINT user_signup_campaigns_organization_id_organization_id_fk FOREIGN KEY (organization_id) REFERENCES public.organization(id) ON DELETE SET NULL;


--
-- Name: user_signup_campaigns user_signup_campaigns_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.user_signup_campaigns
    ADD CONSTRAINT user_signup_campaigns_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- Name: weekly_report_sends weekly_report_sends_user_id_user_id_fk; Type: FK CONSTRAINT; Schema: public; Owner: -
--

ALTER TABLE ONLY public.weekly_report_sends
    ADD CONSTRAINT weekly_report_sends_user_id_user_id_fk FOREIGN KEY (user_id) REFERENCES public."user"(id) ON DELETE CASCADE;


--
-- PostgreSQL database dump complete
--

\unrestrict J22O6lLwNXeThewsWlROQR2bokohv6RE0VkKzr0IoMiQDjGPQrYwlMEbxVZrNKA


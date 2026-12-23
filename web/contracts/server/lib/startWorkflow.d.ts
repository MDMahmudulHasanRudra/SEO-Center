/**
 * `workflow.create` with the engine's passing failures absorbed. The engine
 * refuses a create now and then, during a network incident or on an internal
 * error, and the job would otherwise fail the moment it was asked for. A
 * refused create whose instance exists all the same went through and only
 * its reply was lost, so that instance counts as started rather than being
 * created twice. Only a confirmed create returns true, since another caller
 * could have started the active instance. Throw if every attempt fails.
 */
export declare function startWorkflow<P>(workflow: Workflow<P>, options: WorkflowInstanceCreateOptions<P> & {
    id: string;
}, label: string): Promise<boolean>;
export type WorkflowStatus = Awaited<ReturnType<WorkflowInstance["status"]>>;
/** Whether an instance with this status may still write to its run. */
export declare function isWorkflowActive({ status }: WorkflowStatus): boolean;
/**
 * An instance's status, "missing" when the engine says there is no such
 * instance, or null when the lookup itself failed. Reconcilers fail a run only
 * on a status or a confirmed miss: a passing control-plane error is not proof
 * the workflow stopped, and failing a live run frees its slot for a second,
 * paid run while the first one keeps going.
 */
export declare function readWorkflowStatus<P>(workflow: Workflow<P>, id: string): Promise<WorkflowStatus | "missing" | null>;
/**
 * An AI visibility, rank or local rank check still active after this long is stuck:
 * the slowest that finished on hosted took under 6 hours. Its instance may
 * still report "running" (a frozen step on the Docker edition stays
 * "running" for good), so the run would otherwise block its tracker forever.
 */
export declare const STUCK_RUN_AFTER_MS: number;
/**
 * Stops a stuck instance, so it can no longer post paid calls after its run is
 * failed. `get` throws for an unknown id and `terminate` for an instance that
 * already stopped; both leave nothing to stop.
 */
export declare function terminateStuckWorkflow<P>(workflow: Workflow<P>, id: string): Promise<void>;

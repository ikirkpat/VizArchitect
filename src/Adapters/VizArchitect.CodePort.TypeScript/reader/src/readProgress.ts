import { ProgressJson, Stage } from "./output";

/**
 * Reports a read's progress through the report function it's given (main.ts passes the writer of
 * progress lines): each stage as it starts, with the number of shown members it goes through, and
 * each member as the current stage reaches it, numbered from 1 within the stage.
 */
export class ReadProgress {
  private stage: Stage = "LoadingProject";
  private memberNumber = 0;

  constructor(private readonly report: (progress: ProgressJson) => void, private readonly memberTotal: number) {
  }

  /** Starts a stage that goes through every shown member. */
  startStage(stage: Stage): void {
    this.start(stage, this.memberTotal);
  }

  /** Starts a stage that doesn't go member by member. */
  startStageWithoutMembers(stage: Stage): void {
    this.start(stage, 0);
  }

  /** Reports the current stage reaching a member, named `Owner.member`. */
  reached(memberName: string): void {
    this.memberNumber++;
    this.report({ stage: this.stage, memberName: memberName, memberNumber: this.memberNumber, memberTotal: this.memberTotal });
  }

  private start(stage: Stage, memberTotal: number): void {
    this.stage = stage;
    this.memberNumber = 0;
    this.report({ stage: stage, memberName: null, memberNumber: 0, memberTotal: memberTotal });
  }
}

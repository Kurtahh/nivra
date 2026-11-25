namespace backend.Exceptions;

public class StepCountNotIncreasedException : Exception
{
    public int CurrentSteps { get; }
    public int SubmittedSteps { get; }

    public StepCountNotIncreasedException(int currentSteps, int submittedSteps)
        : base($"You have already logged {currentSteps} steps today. Enter a number greater than {currentSteps}.")
    {
        CurrentSteps = currentSteps;
        SubmittedSteps = submittedSteps;
    }
}

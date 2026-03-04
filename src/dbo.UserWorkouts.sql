CREATE TABLE [dbo].[UserWorkouts] (
    [user_id]      INT           IDENTITY (1, 1) NOT NULL,
    [workout_type] NVARCHAR (50) NOT NULL,
    [accuracy]     FLOAT (53)    NOT NULL,
    [rep_count]    INT           NOT NULL,
    [sets]         INT           NOT NULL,
    PRIMARY KEY CLUSTERED ([user_id] ASC)
);


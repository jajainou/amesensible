Feature: Find a distribution point
	In order to receive help by myself
	As a Soul In Need without any account
	I want to find the distribution points around me

Scenario: A visitor finds a distribution point nearby without logging in
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And I open the home page
	When I follow "J'ai besoin d'aide"
	Then I see the distribution point "Resto du Sablon"

Scenario: A visitor only looks for a meal
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And the distribution point "Abri du Midi" serving "Shelter" 500 meters away
	And I open the home page
	When I follow "J'ai besoin d'aide"
	And I look for "Manger"
	Then I see the distribution point "Resto du Sablon"
	And I do not see the distribution point "Abri du Midi"

Scenario: A visitor is told when there is no distribution point nearby
	Given I open the home page
	When I follow "J'ai besoin d'aide"
	Then I am told that no distribution point is known in this area

Scenario: A visitor is never told that there is no help when the server does not answer
	Given the distribution point "Resto du Sablon" serving "Food" 300 meters away
	And the server does not answer
	And I open the home page
	When I follow "J'ai besoin d'aide"
	Then I am told that the server does not answer
	When the server answers again
	And I try again
	Then I see the distribution point "Resto du Sablon"

Scenario: A visitor follows the link of a distribution point that no longer exists
	Given I open the home page
	When I open the page of the distribution point 99
	Then I am told that this distribution point does not exist
